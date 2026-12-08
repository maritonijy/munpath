namespace MunPath.Services.Roadmaps;

/// <summary>
/// Verified source links used by the study and practice content.
///
/// Keeping source coverage separate from the lesson prose makes it harder to add
/// new curriculum without also documenting the evidence behind it. A missing lesson
/// mapping fails during application startup instead of rendering an uncited lesson.
/// </summary>
public static class RoadmapReferenceCatalog
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<RoadmapReference>> LessonSources =
        BuildLessonSources();

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<RoadmapReference>> ProgramSources =
        BuildProgramSources();

    public static IReadOnlyList<RoadmapReference> ForLesson(string lessonId)
    {
        if (LessonSources.TryGetValue(lessonId, out var references))
        {
            return references;
        }

        throw new InvalidOperationException(
            $"No verified source is mapped for roadmap lesson '{lessonId}'.");
    }

    public static IReadOnlyList<RoadmapReference> ForProgram(string programCode) =>
        ProgramSources.TryGetValue(programCode, out var references)
            ? references
            : [
                new RoadmapReference(
                    "CHED — Sample or Suggested Curricula for Undergraduate Programs",
                    "https://legacy.ched.gov.ph/sample-suggested-curricula-undergraduate-programs-different-disciplines-aligned-outcomes-based-education/")
            ];

    private static IReadOnlyDictionary<string, IReadOnlyList<RoadmapReference>> BuildLessonSources()
    {
        var map = new Dictionary<string, IReadOnlyList<RoadmapReference>>(StringComparer.OrdinalIgnoreCase);

        var accounting = References(
            ("OpenStax — Principles of Financial Accounting", "https://openstax.org/books/principles-financial-accounting/pages/1-1-explain-the-importance-of-accounting-and-distinguish-between-financial-and-managerial-accounting"));
        Add(map, accounting,
            "accounting-fundamentals", "accounting-principles", "financial-accounting",
            "management-accounting-budget", "management-accounting-costs",
            "accounting-information-systems-process", "accounting-information-systems-controls");

        var accountingStandards = References(
            ("IFRS Foundation — Conceptual Framework", "https://www.ifrs.org/issued-standards/list-of-standards/conceptual-framework/"));
        Add(map, accountingStandards, "accounting-standards");

        var mathematics = References(
            ("OpenStax — Contemporary Mathematics: Understanding Percent", "https://openstax.org/books/contemporary-mathematics/pages/6-1-understanding-percent"));
        Add(map, mathematics, "business-mathematics");

        var computing = References(
            ("GCFGlobal — Computer Basics", "https://edu.gcfglobal.org/en/computerbasics/"),
            ("MDN — Learn Web Development", "https://developer.mozilla.org/en-US/docs/Learn_web_development"));
        Add(map, computing,
            "computing-intro", "programming-fundamentals", "programming-1", "professional-elective",
            "computer-engineering-architecture", "computer-engineering-embedded", "electronics-components",
            "electronics-communications", "computer-systems", "office-administration-communication");

        var discreteMathematics = References(
            ("MIT OpenCourseWare — Mathematics for Computer Science", "https://ocw.mit.edu/courses/6-042j-mathematics-for-computer-science-fall-2010/"));
        Add(map, discreteMathematics, "discrete-math");

        var education = References(
            ("DepEd Order No. 42, s. 2017 — Philippine Professional Standards for Teachers", "https://www.deped.gov.ph/2017/08/11/do-42-s-2017-national-adoption-and-implementation-of-the-philippine-professional-standards-for-teachers-2/"),
            ("UNESCO — Education", "https://www.unesco.org/en/education"));
        Add(map, education,
            "learners", "teaching-profession", "learner-centered-teaching", "education-foundations",
            "technical-teacher-assessment", "technical-teacher-instruction", "early-childhood-development",
            "early-childhood-observation", "special-needs-inclusion", "special-needs-support");

        var business = References(
            ("OpenStax — Introduction to Business", "https://openstax.org/books/introduction-business-2e/pages/1-introduction"),
            ("OpenStax — Principles of Management", "https://openstax.org/books/principles-management/pages/1-introduction"));
        Add(map, business,
            "business-intro", "management", "entrepreneurship-opportunity", "entrepreneurship-business-model",
            "hospitality-operations", "hospitality-guest-service", "tourism-management-experience",
            "tourism-management-systems", "real-estate-market", "real-estate-property-management",
            "public-administration-foundations", "public-administration-policy");

        var economics = References(
            ("OpenStax — Principles of Economics", "https://openstax.org/books/principles-economics-3e/pages/1-introduction"));
        Add(map, economics, "managerial-economics");

        var communication = References(
            ("University of Minnesota — Communication in the Real World", "https://open.lib.umn.edu/commpractice/"),
            ("Purdue OWL — Tone, Mood, and Audience", "https://owl.purdue.edu/owl/general_writing/writing_style/diction/tone_mood_audience.html"));
        Add(map, communication,
            "communication-intro", "communication-theory", "writing-communication",
            "mass-communication", "office-administration-communication");

        var criminology = References(
            ("National Institute of Justice — Crime Prevention and Control Research", "https://nij.ojp.gov/about/nij-research-portfolios"),
            ("National Institute of Justice — Crime Scene Investigation Guide", "https://nij.ojp.gov/library/publications/crime-scene-investigation-guide-law-enforcement"));
        Add(map, criminology, "criminology-intro", "justice-system", "investigation");

        var law = References(
            ("Lawphil — Revised Penal Code of the Philippines", "https://lawphil.net/statutes/acts/act1930/act_3815_1930.html"));
        Add(map, law, "crime-and-law", "legal-management-business-law", "legal-management-contracts");

        var politics = References(
            ("OpenStax — Introduction to Political Science", "https://openstax.org/books/introduction-political-science/pages/1-introduction"),
            ("Official Gazette — 1987 Constitution of the Philippines", "https://officialgazette.gov.ph/constitutions/1987-constitution/"));
        Add(map, politics,
            "political-science", "government-politics", "political-theory", "constitution",
            "international-studies-global", "international-studies-research");

        var psychology = References(
            ("OpenStax Psychology 2e", "https://openstax.org/details/books/psychology-2e"));
        Add(map, psychology, "intro-psychology", "general-psychology", "biological-psychology");

        var statistics = References(
            ("OpenStax — Introductory Statistics 2e", "https://openstax.org/details/books/introductory-statistics-2e"));
        Add(map, statistics, "psych-statistics");

        var engineering = References(
            ("NIST — SI Units and the International System of Units", "https://www.nist.gov/pml/owm/metric-si/si-units"),
            ("OpenStax — University Physics", "https://openstax.org/details/books/university-physics-volume-1"));
        Add(map, engineering,
            "architecture-design", "architecture-building-systems", "engineering-mathematics",
            "engineering-design-process", "engineering-safety-systems", "civil-engineering-systems",
            "civil-engineering-materials", "electrical-engineering-circuits", "electrical-engineering-power",
            "mechanical-engineering-forces", "mechanical-engineering-energy", "environmental-engineering-water",
            "environmental-engineering-wastewater");

        var qualityAndProcess = References(
            ("NIST — Baldrige Performance Excellence Program", "https://www.nist.gov/baldrige"),
            ("ISO — Quality Management Principles", "https://www.iso.org/quality-management-principles.html"));
        Add(map, qualityAndProcess, "industrial-engineering-process", "industrial-engineering-quality");

        var environmental = References(
            ("United States EPA — Water Topics", "https://www.epa.gov/water-topics"),
            ("United States EPA — Wastewater Basics", "https://www.epa.gov/wastewater-treatment"));
        Add(map, environmental, "environmental-engineering-water", "environmental-engineering-wastewater");

        var customs = References(
            ("Philippine Bureau of Customs", "https://customs.gov.ph/"),
            ("World Customs Organization — What Is Customs?", "https://www.wcoomd.org/en/about-us/what-is-the-wco/what-is-customs.aspx"));
        Add(map, customs, "customs-administration-trade", "customs-administration-compliance");

        var socialWork = References(
            ("CHED CMO No. 39, s. 2017 — Bachelor of Science in Social Work", "https://legacy.ched.gov.ph/wp-content/uploads/2017/10/CMO-39-s-2017.pdf"),
            ("International Federation of Social Workers — Global Definition of Social Work", "https://www.ifsw.org/what-is-social-work/global-definition-of-social-work/"));
        Add(map, socialWork, "social-work-community", "social-work-practice");

        var inclusiveEducation = References(
            ("CHED CMO No. 77, s. 2017 — Bachelor of Special Needs Education", "https://legacy.ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-77-s.-2017.pdf"),
            ("UNESCO — Inclusion in Education", "https://www.unesco.org/en/inclusion-education"));
        Add(map, inclusiveEducation, "special-needs-inclusion", "special-needs-support");

        var records = References(
            ("National Archives of the United States — Records Management", "https://www.archives.gov/records-mgmt"));
        Add(map, records, "office-administration-workflow");

        var security = References(
            ("NIST — Cybersecurity Framework", "https://www.nist.gov/cyberframework"));
        Add(map, security, "security-management-risk", "security-management-response");

        return map;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<RoadmapReference>> BuildProgramSources()
    {
        var chedCurricula = References(
            ("CHED — Sample or Suggested Curricula for Undergraduate Programs", "https://legacy.ched.gov.ph/sample-suggested-curricula-undergraduate-programs-different-disciplines-aligned-outcomes-based-education/"));
        var ched2017 = References(
            ("CHED — 2017 Memorandum Orders and Program Standards", "https://legacy.ched.gov.ph/2017-ched-memorandum-orders/"));

        return new Dictionary<string, IReadOnlyList<RoadmapReference>>(StringComparer.OrdinalIgnoreCase)
        {
            ["ACT"] = References(("CHED CMO No. 13, s. 2021 — Associate in Computer Technology", "https://ched.gov.ph/wp-content/uploads/CMO-No.-13-S.-2021.pdf")),
            ["BEED"] = References(("CHED CMO No. 74, s. 2017 — Bachelor of Elementary Education", "https://ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-74-s.-2017.pdf")),
            ["BSBA"] = References(("CHED CMO No. 17, s. 2017 — Bachelor of Science in Business Administration", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-17-s-2017.pdf")),
            ["BSED"] = References(("CHED CMO No. 75, s. 2017 — Bachelor of Secondary Education", "https://ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-75-s.-2017.pdf")),
            ["COMM"] = References(("CHED CMO No. 35, s. 2017 — Bachelor of Arts in Communication", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-35-s-2017.pdf")),
            ["CRIM"] = References(("CHED CMO No. 05, s. 2018 — Bachelor of Science in Criminology", "https://ched.gov.ph/wp-content/uploads/2018/05/CMO-No.-05-s.-2018-PSG-for-BS-Criminology.pdf")),
            ["CS"] = References(("CHED CMO No. 25, s. 2015 — Computing Programs", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-no.-25-s.-2015.pdf")),
            ["IT"] = References(("CHED CMO No. 25, s. 2015 — Computing Programs", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-no.-25-s.-2015.pdf")),
            ["POLSCI"] = References(("CHED CMO No. 51, s. 2017 — Bachelor of Arts in Political Science", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-51-s-2017.pdf")),
            ["PSYCH"] = References(("CHED CMO No. 34, s. 2017 — Undergraduate Programs in Psychology", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-34-s-2017.pdf")),
            ["BSA"] = References(("CHED CMO No. 27, s. 2017 — Bachelor of Science in Accountancy", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-27-s-2017.pdf")),
            ["BSAIS"] = References(("CHED CMO No. 30, s. 2017 — Bachelor of Science in Accounting Information Systems", "https://legacy.ched.gov.ph/wp-content/uploads/2017/10/CMO-30-s-2017.pdf")),
            ["BSMA"] = References(("CHED CMO No. 28, s. 2017 — Bachelor of Science in Management Accounting", "https://legacy.ched.gov.ph/wp-content/uploads/2017/10/CMO-28-s-2017.pdf")),
            ["BSW"] = References(("CHED CMO No. 39, s. 2017 — Bachelor of Science in Social Work", "https://legacy.ched.gov.ph/wp-content/uploads/2017/10/CMO-39-s-2017.pdf")),
            ["BSNED"] = References(("CHED CMO No. 77, s. 2017 — Bachelor of Special Needs Education", "https://legacy.ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-77-s.-2017.pdf")),
            ["ARCH"] = chedCurricula,
            ["ENGR"] = chedCurricula,
            ["CE"] = chedCurricula,
            ["CPE"] = chedCurricula,
            ["EE"] = chedCurricula,
            ["ECE"] = chedCurricula,
            ["ENVE"] = chedCurricula,
            ["IE"] = chedCurricula,
            ["ME"] = chedCurricula,
            ["BAIS"] = ched2017,
            ["BSCA"] = ched2017,
            ["BSENT"] = ched2017,
            ["BSHM"] = ched2017,
            ["BSISM"] = ched2017,
            ["BSLM"] = ched2017,
            ["BSOA"] = ched2017,
            ["BSREM"] = ched2017,
            ["BSTM"] = ched2017,
            ["BTVTED"] = ched2017,
            ["PAD"] = ched2017
        };
    }

    private static IReadOnlyList<RoadmapReference> References(
        params (string Title, string Url)[] references) =>
        references
            .Select(reference => new RoadmapReference(reference.Title, reference.Url))
            .ToArray();

    private static void Add(
        IDictionary<string, IReadOnlyList<RoadmapReference>> map,
        IReadOnlyList<RoadmapReference> references,
        params string[] lessonIds)
    {
        foreach (var lessonId in lessonIds)
        {
            map[lessonId] = references;
        }
    }
}
