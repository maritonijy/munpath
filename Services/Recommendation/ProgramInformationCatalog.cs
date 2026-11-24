namespace MunPath.Services.Recommendation;

public sealed record ProgramInformation(
    string TypicalDuration,
    string MainFocus,
    IReadOnlyList<string> CareerPaths);

public static class ProgramInformationCatalog
{
    private static readonly IReadOnlyDictionary<string, ProgramInformation> Programs =
        new Dictionary<string, ProgramInformation>(StringComparer.OrdinalIgnoreCase)
        {
            ["BSA"] = new("Typically 4 years", "Financial reporting, auditing, taxation, and business decision-making.", ["Accountant", "Auditor", "Tax associate", "Financial analyst"]),
            ["ACT"] = new("Typically 2 years", "Applied computing, programming fundamentals, and computer systems.", ["Computer support specialist", "Junior programmer", "IT support technician", "Web support associate"]),
            ["BEED"] = new("Typically 4 years", "Teaching methods and child development for elementary education.", ["Elementary school teacher", "Learning support assistant", "Education program staff"]),
            ["BSBA"] = new("Typically 4 years", "Business operations, management, marketing, and organizational planning.", ["Management trainee", "Marketing associate", "Operations assistant", "Small business owner"]),
            ["BSED"] = new("Typically 4 years", "Teaching methods and subject knowledge for secondary education.", ["Secondary school teacher", "Subject tutor", "Education program staff"]),
            ["COMM"] = new("Typically 4 years", "Media, communication strategy, writing, and public communication.", ["Writer", "Public relations associate", "Broadcast or media production staff", "Communications officer"]),
            ["CRIM"] = new("Typically 4 years", "Criminal justice, law enforcement, investigation, and public safety.", ["Law enforcement officer", "Correctional services officer", "Crime research assistant", "Security officer"]),
            ["CS"] = new("Typically 4 years", "Algorithms, software development, computing theory, and data.", ["Software developer", "Systems analyst", "Quality assurance tester", "Data analyst"]),
            ["IT"] = new("Typically 4 years", "Building and managing information systems, networks, and technology services.", ["IT support specialist", "Network administrator", "Systems administrator", "Web developer"]),
            ["POLSCI"] = new("Typically 4 years", "Government, political systems, public policy, and international relations.", ["Policy research assistant", "Government staff", "Legislative aide", "Advocacy or community program staff"]),
            ["PSYCH"] = new("Typically 4 years", "Human behavior, mental processes, research, and psychological assessment foundations.", ["Human resources associate", "Research assistant", "Community program staff", "Guidance office assistant"]),
            ["ARCH"] = new("Typically 5 years", "Building and space design: architectural drawing, structures, building technology, and site planning.", ["Architectural designer", "CAD drafter", "Site planning assistant", "Building documentation staff"]),
            ["CE"] = new("Typically 4 years", "Structural, geotechnical, transportation, and water-resource engineering for built infrastructure.", ["Civil engineering aide", "Site engineer assistant", "Structural drafting staff", "Construction project support"]),
            ["CPE"] = new("Typically 4 years", "Computer hardware, embedded systems, electronics, and software integration.", ["Hardware engineering assistant", "Embedded systems developer", "Network engineer assistant", "Firmware tester"]),
            ["EE"] = new("Typically 4 years", "Power systems, electrical machines, controls, and electrical installation design.", ["Electrical engineering assistant", "Power systems support staff", "Controls technician", "Electrical design drafter"]),
            ["ECE"] = new("Typically 4 years", "Electronics, communications, signal processing, and semiconductor-based systems.", ["Electronics engineering assistant", "Communications technician", "PCB design support", "Test engineer assistant"]),
            ["ENVE"] = new("Typically 4 years", "Water supply, wastewater, sanitation, air quality, and environmental health engineering.", ["Sanitary engineering assistant", "Water quality analyst", "Environmental compliance staff", "Wastewater operations support"]),
            ["IE"] = new("Typically 4 years", "Production planning, operations research, quality engineering, and process improvement.", ["Production planning assistant", "Quality assurance analyst", "Process improvement associate", "Operations analyst"]),
            ["ME"] = new("Typically 4 years", "Machine design, thermodynamics, manufacturing, and mechanical systems.", ["Mechanical engineering assistant", "CAD designer", "Manufacturing support engineer", "Maintenance planner"]),
            ["MICRO"] = new("Typically 4 years", "Semiconductor devices, micro and nanofabrication, integrated circuits, and electronics testing.", ["Semiconductor process technician", "IC layout support", "Electronics test engineer assistant", "Fabrication laboratory staff"]),
            ["RAIL"] = new("Typically 4 years", "Railway systems, rolling stock, rail operations, and engineering management.", ["Railway operations analyst", "Rail maintenance planner", "Track works support staff", "Transport project assistant"])
        };

    public static ProgramInformation Get(string programCode) =>
        Programs.TryGetValue(ProgramDisplayCatalog.Normalize(programCode), out var information)
            ? information
            : new ProgramInformation(
                "Varies by institution",
                "Program details depend on the college and its curriculum.",
                ["Check with the college for related career options"]);
}
