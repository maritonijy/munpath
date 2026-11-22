
using Microsoft.EntityFrameworkCore;
using munpath.Models;
using MunPath.Models.EmailVerification;
using MunPath.Models.Roles;
using MunPath.Models.Recommendation;
using MunPath.Models.User;
using MunPath.Models.Evaluation;
using MunPath.Models.Security;
using MunPathProject.Models;

namespace MunPath.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<RoleModel> Roles { get; set; }
        public DbSet<UserModel> Users { get; set; }
        public DbSet<UserPreferenceModel> UserPreferences { get; set; }
        public DbSet<ExternalLoginModel> ExternalLogins { get; set; }
        public DbSet<EmailVerificationModel> EmailVerifications { get; set; }
        public DbSet<StudentAcademicRecord> studentAcademicRecords { get; set; }
        public DbSet<StudentProgramMatchModel> StudentProgramMatches { get; set; }
        public DbSet<StudentRoadmapProgressModel> StudentRoadmapProgress { get; set; }
        public DbSet<AssessmentHistoryModel> AssessmentHistory { get; set; }
        public DbSet<SystemEvaluationModel> SystemEvaluations { get; set; }
        public DbSet<SecurityAttackCounterModel> SecurityAttackCounters { get; set; }
        public DbSet<MunPathToken> MunPathTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User - Role relationship
            modelBuilder.Entity<UserModel>()
                .HasOne(user => user.Role)
                .WithMany()
                .HasForeignKey(user => user.RoleName)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);

            // Unique email constraint
            modelBuilder.Entity<UserModel>()
                .HasIndex(user => user.Email)
                .IsUnique();

            modelBuilder.Entity<UserPreferenceModel>(entity =>
            {
                entity.HasKey(preference => preference.UserId);

                entity.Property(preference => preference.NotifyAssessmentReminders).HasDefaultValue(true);
                entity.Property(preference => preference.NotifyRoadmapProgress).HasDefaultValue(true);
                entity.Property(preference => preference.NotifyLessonUnlocked).HasDefaultValue(true);
                entity.Property(preference => preference.NotifyLearningUpdates).HasDefaultValue(true);
                entity.Property(preference => preference.Theme).HasDefaultValue(UserPreferenceSettings.DefaultTheme);
                entity.Property(preference => preference.FontSize).HasDefaultValue(UserPreferenceSettings.DefaultFontSize);

                entity.HasOne<UserModel>()
                    .WithOne()
                    .HasForeignKey<UserPreferenceModel>(preference => preference.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ExternalLoginModel>(entity =>
            {
                entity.HasIndex(login => new { login.Provider, login.ProviderKey })
                    .IsUnique();

                entity.HasOne(login => login.User)
                    .WithMany()
                    .HasForeignKey(login => login.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // User - StudentAcademicRecord one-to-one relationship
            modelBuilder.Entity<StudentAcademicRecord>()
                .HasOne(s => s.User)
                .WithOne()
                .HasForeignKey<StudentAcademicRecord>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<StudentAcademicRecord>()
                .HasIndex(s => s.UserId)
                .IsUnique();

            modelBuilder.Entity<StudentProgramMatchModel>(entity =>
            {
                entity.ToTable("student_program_matches", table =>
                {
                    table.HasCheckConstraint(
                        "CK_student_program_matches_score",
                        "score >= 0 AND score <= 1");
                });

                entity.HasIndex(match => new { match.UserId, match.ProgramCode })
                    .IsUnique();

                entity.HasOne<UserModel>()
                    .WithMany()
                    .HasForeignKey(match => match.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<StudentRoadmapProgressModel>(entity =>
            {
                entity.Property(progress => progress.ExperiencePoints).HasDefaultValue(0);
                entity.HasIndex(progress => new { progress.UserId, progress.ProgramCode, progress.LessonId })
                    .IsUnique();

                entity.HasOne<UserModel>()
                    .WithMany()
                    .HasForeignKey(progress => progress.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AssessmentHistoryModel>(entity =>
            {
                entity.HasIndex(history => new { history.UserId, history.CompletedAtUtc });
                entity.HasOne<UserModel>()
                    .WithMany()
                    .HasForeignKey(history => history.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<SystemEvaluationModel>(entity =>
            {
                entity.HasIndex(evaluation => evaluation.SubmittedAtUtc);
                entity.Property(evaluation => evaluation.SubmittedAtUtc)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP");
            });

            modelBuilder.Entity<SecurityAttackCounterModel>(entity =>
            {
                entity.HasKey(counter => counter.AttackType);
                entity.HasIndex(counter => counter.AttackCategory);
            });

            // Email verification constraints
            modelBuilder.Entity<EmailVerificationModel>(entity =>
            {
                entity.ToTable("email_verifications", table =>
                {
                    table.HasCheckConstraint(
                        "CK_email_verifications_attempts",
                        "attempts >= 0"
                    );
                });

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                    .ValueGeneratedOnAdd();

                entity.Property(e => e.UserId)
                    .HasColumnName("user_id")
                    .IsRequired();

                entity.Property(e => e.OtpHash)
                    .HasColumnName("otp_hash")
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(e => e.ExpiresAtUtc)
                    .HasColumnName("expires_at_utc")
                    .IsRequired();

                entity.Property(e => e.Attempts)
                    .HasColumnName("attempts")
                    .HasDefaultValue(0)
                    .IsRequired();

                entity.Property(e => e.CreatedAtUtc)
                    .HasColumnName("created_at_utc")
                    .IsRequired();

                entity.Property(e => e.IsUsed)
                    .HasColumnName("is_used")
                    .HasDefaultValue(false)
                    .IsRequired();

                // Index for looking up verifications by user
                entity.HasIndex(e => e.UserId)
                    .IsUnique()
                    .HasFilter("\"is_used\" = false")
                    .HasDatabaseName("IX_email_verifications_user_id_unused");

                // User - EmailVerification relationship
                entity.HasOne(e => e.users)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<MunPathToken>(entity =>
            {
                entity.ToTable("munpath_tokens");
                entity.HasKey(token => token.Id);

                entity.Property(token => token.Id)
                    .HasColumnName("id")
                    .ValueGeneratedOnAdd();

                entity.Property(token => token.TokenHash)
                    .HasColumnName("token_hash")
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(token => token.Expiration)
                    .HasColumnName("expiration")
                    .IsRequired();

                entity.Property(token => token.IsUsed)
                    .HasColumnName("is_used")
                    .HasDefaultValue(false)
                    .IsRequired();

                entity.Property(token => token.UserId)
                    .HasColumnName("user_id")
                    .IsRequired();

                entity.HasIndex(token => token.TokenHash)
                    .IsUnique();

                entity.HasOne<UserModel>()
                    .WithMany()
                    .HasForeignKey(token => token.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }

    }
}
