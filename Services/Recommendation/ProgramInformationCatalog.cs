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
            ["RAIL"] = new("Typically 4 years", "Railway systems, rolling stock, rail operations, and engineering management.", ["Railway operations analyst", "Rail maintenance planner", "Track works support staff", "Transport project assistant"]),
            ["PAD"] = new("Typically 4 years", "Public administration, governance, policy implementation, and public service management.", ["Government administrative staff", "Policy research assistant", "Local government officer", "Public affairs associate"]),
            ["BSMA"] = new("Typically 4 years", "Management accounting, cost analysis, budgeting, and internal reporting.", ["Management accountant", "Cost analyst", "Budget assistant", "Internal audit staff"]),
            ["BSISM"] = new("Typically 4 years", "Security management, risk assessment, safety operations, and protective services.", ["Security officer", "Safety and security coordinator", "Risk assessment assistant", "Security operations staff"]),
            ["BSW"] = new("Typically 4 years", "Social welfare, community development, case management, and social policy.", ["Social welfare assistant", "Community organizer", "Case management aide", "NGO program staff"]),
            ["BSAIS"] = new("Typically 4 years", "Accounting processes, business systems, and financial information technology.", ["Accounting systems analyst", "Bookkeeping systems support", "Audit assistant", "Financial systems staff"]),
            ["BSENT"] = new("Typically 4 years", "New venture creation, small business operations, and entrepreneurial planning.", ["Business owner", "Startup operations associate", "Sales and marketing staff", "Business development assistant"]),
            ["BSLM"] = new("Typically 4 years", "Business law foundations, contracts, compliance, and legal office practice.", ["Legal assistant", "Contracts and compliance staff", "Corporate legal support", "Paralegal aide"]),
            ["BAIS"] = new("Typically 4 years", "International relations, global studies, diplomacy, and area studies.", ["Research assistant", "International program staff", "Foreign affairs support staff", "NGO program assistant"]),
            ["BSTM"] = new("Typically 4 years", "Tourism operations, travel services, destination planning, and visitor experience.", ["Tourism officer", "Travel operations staff", "Destination marketing assistant", "Hotel and tour coordinator"]),
            ["BSHM"] = new("Typically 4 years", "Hotel and restaurant operations, hospitality service, and food service management.", ["Hotel operations staff", "Restaurant supervisor trainee", "Front office associate", "Events and banquet staff"]),
            ["BSCA"] = new("Typically 4 years", "Customs procedures, trade documentation, tariffs, and border compliance.", ["Customs broker assistant", "Import-export documentation staff", "Trade compliance assistant", "Logistics coordinator"]),
            ["BSREM"] = new("Typically 4 years", "Real estate practice, property management, valuation basics, and sales.", ["Real estate sales associate", "Property management assistant", "Leasing staff", "Valuation support staff"]),
            ["BTVTED"] = new("Typically 4 years", "Technical-vocational teaching, trade skills, and training delivery.", ["TVL teacher", "Technical trainer", "Skills training assistant", "Workshop instructor"]),
            ["BSOA"] = new("Typically 4 years", "Office systems, records management, and administrative support.", ["Administrative assistant", "Office supervisor trainee", "Records staff", "Executive assistant"]),
            ["BECED"] = new("Typically 4 years", "Early childhood development, play-based teaching, and preschool practice.", ["Preschool teacher", "Child development assistant", "Early learning program staff"]),
            ["BSNED"] = new("Typically 4 years", "Special needs education, inclusive teaching, and individualized support.", ["Special education teacher", "Learning support assistant", "Inclusive education staff"])
        };

    public static ProgramInformation Get(string programCode) =>
        Programs.TryGetValue(ProgramDisplayCatalog.Normalize(programCode), out var information)
            ? information
            : new ProgramInformation(
                "Varies by institution",
                "Program details depend on the college and its curriculum.",
                ["Check with the college for related career options"]);
}
