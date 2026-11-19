namespace MunPath.Services.Roadmaps;

public sealed record RoadmapQuestion(
    string Prompt,
    IReadOnlyList<string> Options,
    int CorrectOption,
    string Explanation);

public sealed record RoadmapLesson(
    string Id,
    string Title,
    int Units,
    string LearningFocus,
    IReadOnlyList<string> LearningObjectives,
    IReadOnlyList<string> Documentation,
    IReadOnlyList<string> WorkedExample,
    string PracticeChallenge,
    string KeyTakeaway,
    IReadOnlyList<RoadmapReference> References,
    IReadOnlyList<RoadmapQuestion> Quiz);

public sealed record RoadmapStudyGuide(IReadOnlyList<string> Steps, string PracticeChallenge);

public sealed record RoadmapYear(int Year, string Stage, IReadOnlyList<string> Subjects);

public sealed record RoadmapReference(string Title, string Url);

public sealed record ProgramRoadmap(
    string Code,
    string Title,
    string Duration,
    string LearningFocus,
    string? ScopeNote,
    IReadOnlyList<RoadmapLesson> Lessons,
    IReadOnlyList<RoadmapYear> Years,
    IReadOnlyList<RoadmapReference> References);

public static class ProgramRoadmapCatalog
{
    private static readonly IReadOnlyDictionary<string, ProgramRoadmap> Programs =
        new Dictionary<string, ProgramRoadmap>(StringComparer.OrdinalIgnoreCase)
        {
            ["ACCT"] = Create("ACCT", "Accounting / Accounting Technology", "Varies by institution", "Bookkeeping, accounting concepts, financial transactions, and business mathematics.",
                "The supplied document says the ACCT title needs confirmation. This roadmap treats it provisionally as Accounting Technology-oriented.",
                [
                    L("accounting-fundamentals", "Fundamentals of Accounting", "Record and organize business transactions.",
                        ["Accounting is the process of identifying, recording, and communicating financial activity. A useful first step is to identify which accounts a transaction affects.", "The basic accounting equation is Assets = Liabilities + Owner's Equity. Every recorded transaction must keep the equation balanced."],
                        Q("Which equation is the foundation of double-entry accounting?", "Assets = Liabilities + Owner's Equity", "Assets = Revenue − Expenses", "Cash = Assets + Liabilities", 0),
                        Q("A business buys equipment with cash. Which two account groups change?", "Equipment increases and cash decreases", "Revenue increases and liabilities decrease", "Owner's equity increases and expenses decrease", 1)),
                    L("accounting-principles", "Basic Accounting Principles", "Use consistent records and balanced entries.",
                        ["A transaction should be supported by evidence such as a receipt, invoice, or official record. Clear source documents make it easier to verify what happened.", "In double-entry bookkeeping, each transaction affects at least two accounts. Total debits and total credits must be equal."],
                        Q("What must be true for a balanced journal entry?", "Total debits equal total credits", "Every account has a debit balance", "Every transaction changes cash", 0),
                        Q("What is the main purpose of a source document?", "To provide evidence for a recorded transaction", "To replace the ledger", "To calculate a business's market value", 0)),
                    L("business-mathematics", "Business Mathematics", "Apply arithmetic to prices, costs, and business decisions.",
                        ["Business mathematics helps describe everyday financial decisions. Percentages are useful for discounts, markups, and rates; ratios help compare quantities.", "To find a percentage of an amount, convert the percentage to a decimal and multiply. For example, 10% of ₱500 is 0.10 × ₱500 = ₱50."],
                        Q("What is 10% of ₱500?", "₱50", "₱5", "₱450", 0),
                        Q("A ratio is most useful for what?", "Comparing quantities", "Recording a journal entry", "Replacing a budget", 0))
                ]),
            ["ACT"] = Create("ACT", "Associate in Computer Technology", "Typically 2 years", "Computer fundamentals, programming logic, problem-solving, and digital literacy.", null,
                [
                    L("computing-intro", "Introduction to Computing", "Understand how computer systems receive, process, store, and share information.",
                        ["A computer system combines hardware and software. Hardware includes physical devices; software provides instructions that tell a device what to do.", "Computers process input according to instructions, then produce output. Storage keeps data available for later use."],
                        Q("Which part of a computer system provides the instructions?", "Software", "Hardware", "A peripheral cable", 0),
                        Q("What does a computer do with input?", "Processes it according to instructions", "Always deletes it", "Turns it directly into hardware", 0)),
                    L("programming-fundamentals", "Fundamentals of Programming", "Break a task into clear, ordered instructions.",
                        ["A program is a set of instructions. Before coding, describe the problem, identify the expected result, and plan steps that transform the input into that result.", "Sequence, selection, and repetition are common control structures. Selection chooses between paths; repetition performs a step more than once."],
                        Q("Which control structure repeats a set of instructions?", "Repetition", "Selection", "Output", 0),
                        Q("What is a good first step when solving a programming problem?", "Understand the input, task, and expected output", "Write random code until it works", "Choose variable colors", 0)),
                    L("professional-elective", "Professional Track / Elective", "Explore a technology area through a focused, practical task.",
                        ["An elective or professional track lets students explore a specific area. The exact subject depends on the college and its approved curriculum.", "A small project is a useful way to practice: define a user need, choose an appropriate tool, build a simple solution, and check whether it works."],
                        Q("Why can the content of a professional elective vary?", "The college selects the track and curriculum", "Electives never teach practical skills", "All colleges use identical elective subjects", 0),
                        Q("What should you do after building a small solution?", "Test whether it meets the intended need", "Assume it works without checking", "Remove the user's requirements", 0))
                ]),
            ["BEED"] = Create("BEED", "Bachelor of Elementary Education", "Typically 4 years", "Child development, teaching fundamentals, classroom learning, and educational foundations.", null,
                [
                    L("learners", "Child and Adolescent Learners and Learning Principles", "Connect learner development with classroom planning.",
                        ["Learners differ in their prior knowledge, interests, pace, and needs. Teachers use observation and assessment to understand these differences.", "A lesson is more useful when its activities match the learners' developmental level and help them connect new ideas with what they already know."],
                        Q("Why should a teacher consider learner development when planning a lesson?", "To choose suitable goals and activities", "To make every learner work at the same pace", "To avoid checking student understanding", 0),
                        Q("What can help a teacher understand learners' needs?", "Observation and assessment", "Guessing without evidence", "Using the same activity regardless of results", 0)),
                    L("teaching-profession", "The Teaching Profession", "Understand the teacher's responsibilities and professional role.",
                        ["Teaching involves supporting learning, acting ethically, communicating with families and colleagues, and creating a respectful classroom.", "Professional practice includes preparation, fairness, care for learners, and continued learning."],
                        Q("Which action reflects professional teaching practice?", "Treat learners fairly and prepare lessons carefully", "Share private student information casually", "Use one assessment result to label a learner permanently", 0),
                        Q("Why do teachers continue learning after graduation?", "To improve practice and respond to learners' needs", "Because lesson planning is unnecessary", "To avoid collaborating with colleagues", 0)),
                    L("education-foundations", "Foundations of Education", "Explore the purposes and contexts of education.",
                        ["Education is shaped by learners, families, communities, institutions, and society. Its goals include developing knowledge, skills, values, and participation.", "Understanding educational foundations helps future teachers reflect on why schools teach particular ideas and how learning can support communities."],
                        Q("Which group can shape a learner's educational experience?", "Learners, families, communities, and schools", "Only the classroom walls", "Only the textbook publisher", 0),
                        Q("Why study the foundations of education?", "To understand the purposes and context of schooling", "To avoid thinking about learning goals", "To replace subject knowledge", 0))
                ]),
            ["BSBA"] = Create("BSBA", "Bachelor of Science in Business Administration", "Typically 4 years", "Business operations, management, financial literacy, and decision-making.", "BSBA majors vary by institution and may include Marketing, Financial Management, Human Resource Management, or Operations Management.",
                [
                    L("business-intro", "Introduction to Business", "Understand how organizations create value and serve customers.",
                        ["A business organizes people and resources to provide products or services. Customers, workers, owners, suppliers, and communities can all be affected by business decisions.", "A basic business analysis asks what need is being served, who the customers are, what resources are required, and how the organization can operate responsibly."],
                        Q("What is a useful starting point when planning a business?", "Identify a need and the people it serves", "Choose a logo before understanding the customer", "Ignore the resources required", 0),
                        Q("Who can be affected by business decisions?", "Customers, workers, owners, suppliers, and communities", "Only the business name", "Only competitors", 0)),
                    L("management", "Principles of Management", "Coordinate people and resources toward shared goals.",
                        ["Management commonly involves planning, organizing, leading, and controlling. These activities help a group set goals, assign work, support people, and review results.", "Good decisions use relevant information and consider both the organization's goals and the people affected."],
                        Q("Which activity sets objectives and selects actions to reach them?", "Planning", "Controlling", "Recording a sale", 0),
                        Q("What does organizing help a manager do?", "Arrange tasks and resources to support goals", "Remove all team roles", "Ignore available resources", 0)),
                    L("financial-accounting", "Financial Accounting", "Use financial records to describe an organization's activity.",
                        ["Financial accounting records transactions and summarizes them into reports. These reports help readers understand an organization's financial position and performance.", "Reliable reports depend on complete records, consistent methods, and clear evidence for transactions."],
                        Q("What do financial reports summarize?", "An organization's financial activity and position", "A manager's personal preferences", "Only future guesses", 0),
                        Q("What supports a reliable accounting report?", "Complete records and evidence for transactions", "Unrecorded cash movements", "Changing methods without explanation", 0)),
                    L("business-mathematics", "Business Mathematics", "Use quantitative reasoning in business situations.",
                        ["Percentages, ratios, and basic equations help compare costs, prices, and quantities. Always identify the amount being compared before calculating.", "A clear calculation includes the formula, the values used, and a check that the answer makes sense in context."],
                        Q("What is 15% of ₱200?", "₱30", "₱15", "₱185", 0),
                        Q("Why check a business calculation against its context?", "To see whether the result is reasonable", "To make the result harder to explain", "To remove the units", 0))
                ]),
            ["BSED"] = Create("BSED", "Bachelor of Secondary Education", "Typically 4 years", "Teaching methods, adolescent development, classroom instruction, and educational foundations.", "BSED majors may include English, Mathematics, Science, Filipino, Social Studies, and other specializations.",
                [
                    L("learners", "Child and Adolescent Learners and Learning Principles", "Plan instruction with adolescent development and learner differences in mind.",
                        ["Adolescent learners develop in different ways and bring varied experiences to class. Teachers use respectful observation and assessment to adapt instruction.", "Learner-centered teaching connects objectives, activities, and assessment so students can actively build understanding."],
                        Q("What should guide the choice of a learning activity?", "The learning objective and learners' needs", "The activity's length alone", "The assumption that every learner is identical", 0),
                        Q("How can assessment help a teacher?", "Show what learners understand and what needs support", "Replace all instruction", "Guarantee that every learner responds identically", 0)),
                    L("teaching-profession", "The Teaching Profession", "Practice ethical, prepared, and reflective teaching.",
                        ["Teachers have responsibilities to learners, families, colleagues, and the broader community. Professional conduct includes fairness, privacy, preparation, and respect.", "Reflection helps teachers identify what worked, what did not, and how to improve future lessons."],
                        Q("Which is an example of professional conduct?", "Protect learner privacy", "Discuss a student's private record publicly", "Use biased treatment", 0),
                        Q("What is the purpose of reflecting on a lesson?", "Improve future teaching decisions", "Avoid listening to learners", "Ensure no lesson ever changes", 0)),
                    L("education-foundations", "Foundations of Education", "Consider the purposes and social context of education.",
                        ["Schools operate within communities and are influenced by culture, history, policies, and social needs.", "Knowing this context helps teachers connect classroom goals with learners' lives and the wider purpose of education."],
                        Q("What can influence how education is organized?", "Community, culture, history, and policy", "Only classroom furniture", "Only the teacher's favorite subject", 0),
                        Q("Why connect classroom learning with learners' lives?", "It gives learning context and meaning", "It prevents students from asking questions", "It removes the need for objectives", 0)),
                    L("learner-centered-teaching", "Facilitating Learner-Centered Teaching", "Design lessons where learners actively work toward clear goals.",
                        ["A learner-centered lesson makes the goal clear and gives students meaningful opportunities to ask questions, practice, discuss, and receive feedback.", "The teacher guides learning, checks understanding, and adjusts support instead of relying only on one-way explanation."],
                        Q("What is a feature of learner-centered instruction?", "Students actively practice toward clear objectives", "Students only copy notes for the entire class", "Assessment is unrelated to the lesson goal", 0),
                        Q("What should a teacher do when checks show confusion?", "Adjust instruction or provide additional support", "Ignore the results", "Move on without considering the learning goal", 0))
                ]),
            ["COMM"] = Create("COMM", "Bachelor of Arts in Communication", "Typically 4 years", "Media literacy, communication principles, writing, public communication, and mass media.", null,
                [
                    L("communication-intro", "Introduction to Communication", "Understand how people create and interpret messages.",
                        ["Communication involves a sender, a message, a channel, a receiver, and feedback. Context affects how a message is understood.", "Effective communication considers the audience and purpose, then uses a suitable channel and clear language."],
                        Q("Why consider the audience when preparing a message?", "Different audiences may interpret or need information differently", "The audience never affects meaning", "It removes the need for a purpose", 0),
                        Q("What does feedback help a communicator understand?", "How a message was received", "Which font is legally required", "Whether the channel can be ignored", 0)),
                    L("communication-theory", "Communication Theory", "Use concepts to examine how messages and audiences interact.",
                        ["Communication theories provide ways to ask questions about messages, channels, audiences, and effects. A theory is a lens for analysis, not a replacement for evidence.", "When analyzing a communication situation, describe the context and support conclusions with observable details."],
                        Q("What is a communication theory useful for?", "Providing a framework for analyzing communication", "Proving a claim without evidence", "Guaranteeing every audience reacts the same way", 0),
                        Q("What should support an analysis of a message's effect?", "Evidence and context", "Assumptions alone", "The number of words in the headline", 0)),
                    L("mass-communication", "Introduction to Mass Communication", "Examine media channels that reach large audiences.",
                        ["Mass communication distributes messages to many people through channels such as broadcast, print, and digital media.", "Media literacy means considering who made a message, what it says, what evidence it uses, and who it may reach."],
                        Q("What distinguishes mass communication?", "Messages are distributed to large audiences", "It can only happen face to face", "It never uses media channels", 0),
                        Q("Which question supports media literacy?", "Who created this message and what evidence supports it?", "Can I share it before checking it?", "Does it confirm what I already believe?", 0)),
                    L("writing-communication", "Writing for Communication", "Write messages that suit a purpose, audience, and channel.",
                        ["Communication writing starts with a clear purpose and audience. Organize ideas so readers can follow the main point and supporting details.", "Editing checks accuracy, clarity, tone, and mechanics. A strong draft is revised to make the message easier to understand."],
                        Q("What should guide the tone of a communication piece?", "Its purpose, audience, and channel", "The writer's mood alone", "A fixed tone for every situation", 0),
                        Q("What is a useful goal of editing?", "Improve clarity and accuracy", "Make the message less organized", "Remove needed context", 0))
                ]),
            ["CRIM"] = Create("CRIM", "Bachelor of Science in Criminology", "Typically 4 years", "Criminal justice, crime prevention, criminal behavior, and law-enforcement fundamentals.", "The exact professional-subject sequence should be checked against the applicable CHED criminology standards and the institution's curriculum.",
                [
                    L("criminology-intro", "Introduction to Criminology", "Study crime, its causes, prevention, and social response.",
                        ["Criminology examines crime, patterns of offending, victims, prevention, and society's responses. It draws on evidence and multiple perspectives.", "Careful analysis avoids assuming that one factor explains every crime. Context and reliable information matter."],
                        Q("What does criminology study?", "Crime, its causes and patterns, prevention, and social response", "Only courtroom procedure", "Only the design of security equipment", 0),
                        Q("Why should crime analysis consider context?", "A single factor rarely explains every case", "Context always proves guilt", "Context makes evidence unnecessary", 0)),
                    L("justice-system", "Philippine Criminal Justice System", "Understand how justice institutions handle cases.",
                        ["A criminal justice system includes institutions and processes that respond to alleged offenses. Each stage has defined roles and legal safeguards.", "Fair processes require respect for rights, reliable evidence, and proper procedure. Allegations are not proof of guilt."],
                        Q("What should guide how a case is handled?", "Law, evidence, due process, and institutional roles", "Rumors and assumptions", "A person's appearance", 0),
                        Q("Does an allegation by itself prove guilt?", "No; evidence and due process are required", "Yes, always", "Only if it is widely shared", 0)),
                    L("crime-and-law", "Introduction to Philippine Crime and Law", "Distinguish legal concepts from assumptions about conduct.",
                        ["Law defines prohibited conduct and procedures for responding to it. Legal analysis depends on applicable rules and facts, not just a person's opinion.", "Students should consult authoritative legal materials and instructors for current rules; introductory study is not legal advice."],
                        Q("What supports a legal conclusion?", "Applicable law and established facts", "A guess about a person's motive", "A social media comment", 0),
                        Q("Why consult authoritative legal materials?", "Legal rules and interpretations require reliable, current sources", "They remove the need to understand facts", "They make every case identical", 0)),
                    L("investigation", "Fundamentals of Criminal Investigation", "Use systematic, lawful, evidence-based inquiry.",
                        ["An investigation gathers and evaluates information to establish what happened. Investigators document sources, preserve evidence, and follow proper procedures.", "Evidence should be assessed for relevance and reliability. Investigators should avoid altering, contaminating, or overstating what evidence shows."],
                        Q("What is a core goal of an investigation?", "Establish facts through lawful, documented inquiry", "Confirm an initial assumption at any cost", "Change evidence to fit a theory", 0),
                        Q("Why document how evidence was handled?", "To support its integrity and later review", "To make it impossible to examine", "To replace the evidence itself", 0))
                ]),
            ["CS"] = Create("CS", "Bachelor of Science in Computer Science", "Typically 4 years", "Programming, computational thinking, mathematical reasoning, and problem-solving.", "CS emphasizes computation, algorithms, and computing theory; the exact curriculum varies by institution.",
                [
                    L("computing-intro", "Introduction to Computing", "Describe how information is represented and processed.",
                        ["Computing systems represent information, follow instructions, and produce results. Understanding input, processing, output, and storage helps explain how programs work.", "An algorithm is a finite sequence of steps for solving a problem. It should be clear enough that each step can be followed."],
                        Q("What is an algorithm?", "A clear sequence of steps for solving a problem", "A physical computer part", "A list of unrelated facts", 0),
                        Q("What does the processing step do?", "Applies instructions to input data", "Always deletes stored files", "Replaces the program's goal", 0)),
                    L("programming-1", "Computer Programming 1", "Write and test basic programs using clear logic.",
                        ["Programming turns a planned algorithm into instructions a computer can execute. Variables hold values; conditions choose a path; loops repeat work.", "Testing with expected and edge-case inputs helps find errors. When a result is wrong, isolate the smallest step that could cause it."],
                        Q("What does a condition help a program do?", "Choose between actions based on a true/false test", "Store every file permanently", "Guarantee that an algorithm is correct", 0),
                        Q("Why test edge cases?", "They can reveal errors hidden by ordinary inputs", "They make debugging impossible", "They replace the need for expected cases", 0)),
                    L("discrete-math", "Discrete Mathematics", "Use logic and structured reasoning to analyze computing problems.",
                        ["Discrete mathematics studies countable structures such as sets, statements, relations, and graphs. These structures help describe many computing problems.", "A proposition is a statement that can be true or false. Logical operators combine propositions so that more complex conditions can be analyzed."],
                        Q("What is a proposition in logic?", "A statement that is either true or false", "A question with no truth value", "A computer's storage device", 0),
                        Q("What can a graph represent in discrete mathematics?", "Objects and relationships between them", "Only a bar chart of business revenue", "A sequence of spoken instructions", 0))
                ]),
            ["IT"] = Create("IT", "Bachelor of Science in Information Technology", "Typically 4 years", "Computer hardware, software, programming, information systems, and technology fundamentals.", "IT focuses on applying and managing technology; the exact curriculum varies by institution.",
                [
                    L("computing-intro", "Introduction to Computing", "Recognize the parts and purpose of an information system.",
                        ["An information system combines people, processes, data, and technology to support work. A computer is one component of a wider system.", "Understanding a user's need helps determine what information should be collected, processed, stored, and protected."],
                        Q("What makes up an information system?", "People, processes, data, and technology", "Hardware alone", "Only a network cable", 0),
                        Q("Why identify the user's need first?", "It guides the design of a useful system", "It avoids defining the problem", "It makes data protection unnecessary", 0)),
                    L("programming-1", "Computer Programming 1", "Use programming logic to create small technology solutions.",
                        ["Programs can automate tasks and process data. A clear solution begins with requirements, then uses step-by-step logic to produce the expected output.", "Testing checks whether the solution works for valid inputs and handles unexpected inputs safely."],
                        Q("What should requirements describe?", "What the solution needs to do", "Only the color of the keyboard", "The developer's unrelated preferences", 0),
                        Q("What is a useful test case?", "An input with an expected result", "A guess with no expected behavior", "A change made after testing is finished", 0)),
                    L("computer-systems", "Computer Systems and Fundamentals", "Understand hardware, software, and how components work together.",
                        ["A computer system includes hardware such as a processor, memory, storage, and input/output devices, together with software that coordinates their work.", "System troubleshooting starts by describing the symptom, checking likely causes, and changing one thing at a time so results can be observed."],
                        Q("Which component temporarily holds data and instructions in active use?", "Memory (RAM)", "A printer", "A monitor stand", 0),
                        Q("Why change one troubleshooting variable at a time?", "It helps identify which change affected the result", "It guarantees the first guess is correct", "It prevents observations", 0))
                ]),
            ["POLSCI"] = Create("POLSCI", "Bachelor of Arts in Political Science", "Typically 4 years", "Government systems, political institutions, public policy, political ideas, and citizenship.", null,
                [
                    L("political-science", "Introduction to Political Science", "Study power, institutions, political behavior, and public decisions.",
                        ["Political science examines how power is organized and used, how institutions operate, and how people participate in collective decisions.", "A careful analysis distinguishes evidence from opinion and considers how institutions and groups affect outcomes."],
                        Q("What is a central topic in political science?", "Power, institutions, political behavior, and public decisions", "Only personal finance", "Only the geography of a country", 0),
                        Q("What should support a political analysis?", "Evidence and clearly stated reasoning", "A slogan alone", "An assumption that one group always agrees", 0)),
                    L("government-politics", "Philippine Government and Politics", "Examine Philippine political institutions and participation.",
                        ["Government institutions have defined powers and responsibilities. Political participation includes activities through which people express views and influence public decisions.", "To understand a current issue, identify the relevant institution, its authority, the people affected, and reliable sources describing the facts."],
                        Q("What is a useful first step in analyzing a public issue?", "Identify the relevant institution and its authority", "Assume every agency has the same role", "Rely only on an unsourced post", 0),
                        Q("Which is an example of political participation?", "Taking part in a lawful public consultation", "Ignoring all public decisions", "Changing a government record without authority", 0)),
                    L("political-theory", "Introduction to Political Theory", "Compare ideas about justice, authority, freedom, and the state.",
                        ["Political theory examines ideas used to justify or criticize political arrangements. Comparing arguments means identifying their claims, reasons, and assumptions.", "A fair comparison represents each argument accurately before evaluating its strengths and limitations."],
                        Q("What is useful when comparing political theories?", "Identify each claim, its reasoning, and assumptions", "Misstate one view to make it easier to reject", "Ignore the context of an argument", 0),
                        Q("What does an assumption do in an argument?", "Provides an idea the argument relies on", "Always proves the conclusion", "Replaces every reason", 0)),
                    L("constitution", "Philippine Constitution", "Understand the constitution as a framework for public authority and rights.",
                        ["A constitution establishes fundamental rules for government, distributes public powers, and recognizes rights and responsibilities.", "Constitutional questions require careful attention to the text, relevant interpretations, and facts. This lesson is an introduction, not legal advice."],
                        Q("What is one role of a constitution?", "Set a framework for government powers and rights", "Replace every statute and regulation", "Give every office unlimited authority", 0),
                        Q("What should a constitutional analysis consider?", "Text, relevant interpretations, and facts", "Only a personal opinion", "Only the title of a news article", 0))
                ]),
            ["PSYCH"] = Create("PSYCH", "Bachelor of Science / Arts in Psychology", "Typically 4 years", "Human behavior, mental processes, psychological foundations, and basic research.", "The degree title and curriculum may be Bachelor of Science or Bachelor of Arts depending on the institution.",
                [
                    L("intro-psychology", "Introduction to Psychology", "Explore the scientific study of behavior and mental processes.",
                        ["Psychology studies behavior and mental processes using systematic observation and research. It includes many perspectives and areas of application.", "Psychological claims should be evaluated using evidence, methods, and limitations rather than stereotypes or isolated anecdotes."],
                        Q("What does psychology study?", "Behavior and mental processes", "Only brain anatomy", "Only personality labels", 0),
                        Q("How should a psychological claim be evaluated?", "Consider evidence, methods, and limitations", "Accept it based on one anecdote", "Assume it applies to every person", 0)),
                    L("general-psychology", "General Psychology", "Connect foundational concepts with everyday behavior.",
                        ["General psychology introduces processes such as learning, memory, perception, motivation, and emotion. These processes interact with a person's context.", "A psychological explanation should describe the concept and avoid treating a group tendency as a rule for every individual."],
                        Q("Which is a foundational topic in general psychology?", "Learning and memory", "Tax accounting", "Network routing", 0),
                        Q("Why avoid applying a group tendency to every individual?", "People and contexts differ", "Psychology never studies groups", "A tendency always proves a diagnosis", 0)),
                    L("psych-statistics", "Psychological Statistics", "Summarize and interpret data carefully.",
                        ["Statistics help researchers describe data and evaluate patterns. A measure such as an average summarizes a set but does not show every individual value.", "A relationship between two variables does not by itself establish that one caused the other. Study design and alternative explanations matter."],
                        Q("What does an average describe?", "A summary of a set of values", "Every individual value exactly", "The cause of an outcome", 0),
                        Q("Does correlation by itself prove causation?", "No", "Yes, in every study", "Only when the sample is large", 0)),
                    L("biological-psychology", "Biological Psychology", "Study how biological processes relate to behavior and mental activity.",
                        ["Biological psychology considers how the brain, nervous system, hormones, and other biological processes relate to behavior and experience.", "Biological factors interact with learning and environment. Avoid reducing a complex behavior to one biological cause without evidence."],
                        Q("What is a focus of biological psychology?", "Relationships between biological processes and behavior", "Only economic policy", "Only the structure of schools", 0),
                        Q("How should biological factors be considered?", "Alongside learning, context, and other relevant influences", "As the only explanation for all behavior", "Without evidence", 0))
                ]),
            ["BSA"] = Create("BSA", "Bachelor of Science in Accountancy", "Typically 4 years", "Financial reporting, accounting standards, economics, and foundational accounting.", null,
                [
                    L("financial-accounting", "Financial Accounting and Reporting", "Summarize financial transactions for informed decisions.",
                        ["Financial accounting records transactions and prepares reports about an entity's financial position and performance.", "Reports are more useful when they are based on complete records, clear evidence, and consistent accounting methods."],
                        Q("What do financial reports communicate?", "An entity's financial position and performance", "Only an owner's personal plans", "Only the number of employees", 0),
                        Q("What helps make financial reporting reliable?", "Complete records and consistent methods", "Changing figures to meet expectations", "Leaving transactions undocumented", 0)),
                    L("accounting-standards", "Conceptual Framework and Accounting Standards", "Use shared concepts and standards to prepare understandable reports.",
                        ["A conceptual framework organizes ideas that guide financial reporting. Accounting standards provide requirements for recognizing, measuring, presenting, and disclosing financial information.", "Consistent standards help readers compare reports, while professional judgment is still needed when applying rules to specific facts."],
                        Q("Why use accounting standards?", "To support consistent and understandable reporting", "To guarantee every business has identical transactions", "To avoid documenting decisions", 0),
                        Q("What does professional judgment help with?", "Applying requirements to the facts of a transaction", "Replacing all standards", "Changing evidence", 0)),
                    L("managerial-economics", "Managerial Economics", "Apply economic reasoning to organizational decisions.",
                        ["Managerial economics applies economic ideas to choices about resources, costs, demand, and production.", "A decision maker compares relevant alternatives and considers constraints, trade-offs, and likely effects rather than assuming resources are unlimited."],
                        Q("What does a trade-off describe?", "A choice that gives up one benefit to gain another", "A transaction with no alternatives", "A guarantee that costs disappear", 0),
                        Q("Why consider constraints in a business decision?", "Resources and choices are limited", "Constraints never affect outcomes", "It removes the need to compare options", 0))
                ])
        };

    public static bool TryGet(string programCode, out ProgramRoadmap roadmap) =>
        Programs.TryGetValue(programCode, out roadmap!);

    public static ProgramRoadmap? Get(string programCode) =>
        Programs.TryGetValue(programCode, out var roadmap) ? roadmap : null;

    private static ProgramRoadmap Create(
        string code,
        string title,
        string duration,
        string focus,
        string? note,
        IReadOnlyList<RoadmapLesson> lessons)
    {
        var years = new List<RoadmapYear>
        {
            new(1, "Foundations and introductory professional subjects", lessons.Select(lesson => $"{lesson.Title} ({lesson.Units} units)").ToArray())
        };
        if (string.Equals(code, "ACT", StringComparison.OrdinalIgnoreCase))
        {
            years.Add(new(2, "Intermediate technical subjects and applied work", ["Continue with technical subjects, professional electives, and practical projects as specified by the institution."]));
        }
        else
        {
            years.Add(new(2, "Foundational and intermediate major subjects", ["Progress into intermediate professional subjects and electives specified by the institution."]));
            years.Add(new(3, "Advanced professional subjects and specialization", ["Build advanced knowledge, explore a specialization, and undertake research as required by the institution."]));
            years.Add(new(4, "Practicum, internship, thesis, and advanced specialization", ["Complete the institution's required practicum, internship, thesis, or advanced specialization."]));
        }

        return new ProgramRoadmap(code, title, duration, focus, note, lessons, years, GetReferences(code));
    }

    private static IReadOnlyList<RoadmapReference> GetReferences(string code) => code.ToUpperInvariant() switch
    {
        "ACT" => [new("CHED CMO No. 13, series of 2021 — Associate in Computer Technology", "https://ched.gov.ph/wp-content/uploads/CMO-No.-13-S.-2021.pdf")],
        "BEED" => [new("CHED CMO No. 74, series of 2017 — Bachelor of Elementary Education", "https://ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-74-s.-2017.pdf")],
        "BSBA" => [new("CHED CMO No. 17, series of 2017 — Bachelor of Science in Business Administration", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-17-s-2017.pdf")],
        "BSED" => [new("CHED CMO No. 75, series of 2017 — Bachelor of Secondary Education", "https://ched.gov.ph/wp-content/uploads/2017/11/CMO-No.-75-s.-2017.pdf")],
        "COMM" => [new("CHED CMO No. 35, series of 2017 — Bachelor of Arts in Communication", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-35-s-2017.pdf")],
        "CRIM" => [new("CHED CMO No. 05, series of 2018 — Bachelor of Science in Criminology", "https://ched.gov.ph/wp-content/uploads/2018/05/CMO-No.-05-s.-2018-PSG-for-BS-Criminology.pdf")],
        "CS" or "IT" => [new("CHED CMO No. 25, series of 2015 — Computer Science, Information Systems, and Information Technology", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-no.-25-s.-2015.pdf")],
        "POLSCI" => [new("CHED CMO No. 51, series of 2017 — Bachelor of Arts in Political Science", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-51-s-2017.pdf")],
        "PSYCH" => [new("CHED CMO No. 34, series of 2017 — Undergraduate Programs in Psychology", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-34-s-2017.pdf")],
        "BSA" => [new("CHED CMO No. 27, series of 2017 — Bachelor of Science in Accountancy", "https://ched.gov.ph/wp-content/uploads/2017/10/CMO-27-s-2017.pdf")],
        _ => []
    };

    private static RoadmapLesson L(
        string id,
        string title,
        string focus,
        IReadOnlyList<string> documentation,
        params RoadmapQuestion[] quiz)
    {
        var guide = GetStudyGuide(id, title, focus);
        var lessonQuiz = quiz.Append(Q(
            $"How should you apply {title} to a new situation?",
            "Use relevant information and the lesson's ideas to explain your reasoning.",
            "Rely on an assumption without checking the situation.",
            "Repeat a term without connecting it to the problem.",
            0,
            $"This lesson focuses on {focus}; apply the concept to the facts and explain your reasoning."))
            .ToArray();

        return new RoadmapLesson(
            id,
            title,
            3,
            focus,
            [
                $"Define the main ideas in {title} using your own words.",
                $"Explain how the ideas connect to this lesson's focus: {focus}",
                "Apply the ideas to a new situation and explain the evidence or reasoning behind your answer."
            ],
            documentation,
            guide.Steps,
            guide.PracticeChallenge,
            $"Remember: {focus}",
            GetLessonReferences(id),
            lessonQuiz);
    }

    private static RoadmapStudyGuide GetStudyGuide(string id, string title, string focus) => id switch
    {
        "accounting-fundamentals" => new(
            ["A shop buys ₱500 of supplies using cash. Identify the two accounts affected: Supplies and Cash.", "Record Supplies as an increase of ₱500 and Cash as a decrease of ₱500.", "Check the accounting equation: total assets have changed in form, but the transaction has not created a liability or owner's equity change.", "Keep the receipt as source evidence and record the transaction in the appropriate journal."],
            "A business buys equipment partly with cash and partly on credit. Name the accounts, calculate each change, and show why the accounting equation remains balanced."),
        "accounting-principles" => new(
            ["Start with a transaction supported by a receipt or invoice.", "Identify every account that changes and whether each account increases or decreases.", "Enter equal total debit and credit amounts in the journal.", "Post the entry to the ledger and compare the totals to catch a recording error."],
            "Create a balanced journal entry for a small business that pays rent in cash. State which document supports the entry and explain your debit and credit choices."),
        "business-mathematics" => new(
            ["A ₱800 item has a 15% discount. Convert 15% to 0.15.", "Calculate the discount: ₱800 × 0.15 = ₱120.", "Subtract the discount from the original price: ₱800 − ₱120 = ₱680.", "Check that the answer is less than the original price because a discount was applied."],
            "Choose a realistic item price, calculate a 10% discount, then find the final price. Show the formula and check that the answer is reasonable."),
        "computing-intro" => new(
            ["A student enters a search phrase into a school library website; this is the input.", "The application follows instructions to search its catalog; this is processing.", "The matching books shown on the screen are output.", "The catalog database stores book records so that they can be searched again later."],
            "Describe the input, processing, output, and storage in an ATM withdrawal or online class registration. Identify the hardware and software involved."),
        "programming-fundamentals" => new(
            ["Problem: decide whether a learner passed using a score out of 100. Input the score.", "Sequence: store the score, then compare it with the passing mark set by the school.", "Selection: if the score meets the mark, display Passed; otherwise, display Needs more practice.", "Test with a score below, equal to, and above the mark so boundary cases are checked."],
            "Write pseudocode that asks for three quiz scores, calculates their average, and displays a result. Include one test case for an invalid score."),
        "professional-elective" => new(
            ["Choose a small technology problem, such as keeping track of borrowed classroom equipment.", "Write down who will use the solution and what information they need.", "Sketch a simple workflow before choosing a tool or building a prototype.", "Test the prototype with a user and revise it when the result does not meet the need."],
            "Plan a tiny project in a technology area that interests you. Write its user need, one feature, a way to test it, and one limitation."),
        "learners" => new(
            ["Begin with one learning objective that every learner should work toward.", "Check what learners already know using a brief question or task.", "Offer more than one suitable way to practice or show understanding, based on observed needs.", "Use the results to decide whether to reteach, provide support, or move to the next concept."],
            "For a lesson on identifying reliable information, suggest two different practice activities and one quick check for understanding. Explain how you would respond to the results."),
        "teaching-profession" => new(
            ["A teacher receives a message containing a learner's private grade information.", "Share the information only through an appropriate, authorized channel with people who need it.", "Use respectful, evidence-based language when discussing the learner's progress.", "Reflect on whether the decision protects the learner and follows school policy."],
            "Describe how a teacher should respond when asked to share a student's personal information in a public group chat. Explain the professional values involved."),
        "education-foundations" => new(
            ["Identify a community need that can affect learning, such as limited access to books or reliable internet.", "Consider how family, culture, language, school resources, and public policy shape the situation.", "Separate observed facts from assumptions about learners or families.", "Use the context to explain why schools may choose particular supports or learning goals."],
            "Choose one factor in your community that affects education. Explain how it may shape a school's priorities without assuming that it affects every learner in the same way."),
        "business-intro" => new(
            ["A school canteen notices students need affordable, quick snacks between classes.", "Identify the customers, the product or service, and resources such as ingredients, workers, and equipment.", "Estimate how the canteen can cover its costs while meeting the need responsibly.", "Consider effects on customers, workers, suppliers, owners, and the school community."],
            "Suggest a small business idea for a need in your community. Identify its customers, resources, value offered, and one responsibility it has to stakeholders."),
        "management" => new(
            ["A student organization plans a one-day book drive with a clear goal and deadline.", "Plan the tasks, materials, budget, and schedule.", "Organize roles so each member knows what to do and where to get help.", "Lead the team during the event, then compare collected books with the goal and discuss what to improve."],
            "Create a simple plan for a school activity. Include one measurable goal, three tasks, who will own them, and how the team will check the result."),
        "financial-accounting" => new(
            ["A small business earns ₱2,000 cash from a sale and pays ₱700 for supplies.", "Record both transactions with supporting documents rather than relying on memory.", "Classify each amount and include it in the appropriate financial records.", "Summarize the period's activity and check that the totals agree with the underlying records."],
            "List two transactions for a small organization, identify the records that would support them, and explain what a reader could learn from a financial report."),
        "communication-intro" => new(
            ["A class officer sends a schedule change through the class group chat.", "Identify the sender, the message, the digital channel, and the intended receivers.", "Notice the context: some students may not see the message immediately or may misunderstand an unclear date.", "Ask for confirmation or feedback so the sender can check that the message was received as intended."],
            "Rewrite an unclear announcement for a specific audience. State the purpose, choose a channel, and add a way for readers to ask questions."),
        "communication-theory" => new(
            ["A public health poster is shared in a community group; treat this as a communication event to analyze.", "Describe the message, its creator, its channel, its intended audience, and the surrounding context.", "Use a communication model or theory to identify what it helps explain and what it leaves out.", "Support your conclusion with features of the actual poster instead of assuming every viewer reacts alike."],
            "Choose an advertisement or public message. Analyze it with one communication concept, then name one piece of evidence that could challenge your interpretation."),
        "mass-communication" => new(
            ["A news story is reposted across several social platforms and reaches a large audience.", "Trace the original publisher and compare the headline with the full report.", "Check the date, evidence, sources, and whether images or quotations have context.", "Decide what can be responsibly shared and what still needs verification."],
            "Compare two posts about the same public issue. Identify the original sources, evidence, intended audience, and any information that remains unverified."),
        "writing-communication" => new(
            ["Purpose: ask classmates to attend a school information session. Audience: senior high school students.", "Lead with the essential information: what, when, where, and why it matters.", "Organize details in a useful order and choose a tone suitable for the channel.", "Edit for accuracy, clarity, and missing details; ask a reader whether the action is obvious."],
            "Draft a short announcement for a school activity. Identify its audience and purpose, then revise it to make the key details easy to find."),
        "criminology-intro" => new(
            ["A community reports repeated bicycle thefts near a transit stop.", "Describe the pattern using verified reports, location, timing, and available victim information.", "Consider several possible contributing conditions instead of assuming one cause.", "Compare prevention ideas and identify what evidence would show whether each one helps."],
            "Analyze a fictional pattern of property crime. List facts you would need, two possible explanations, and one prevention measure that could be evaluated."),
        "justice-system" => new(
            ["A person reports a suspected offense; the report is an allegation, not a finding of guilt.", "Identify which institution has authority at each relevant stage, such as investigation, prosecution, adjudication, or correction.", "Track what evidence and procedure are required before a decision can be made.", "Keep individual rights and due process in view throughout the process."],
            "Arrange the broad stages that may follow a reported offense and describe the distinct role of each institution. Do not assume that an allegation proves guilt."),
        "crime-and-law" => new(
            ["Start with a hypothetical act and identify the exact facts that are known, rather than guessing about motive.", "Consult the applicable legal text and check whether it has been amended or interpreted by a court.", "Compare the facts with the legal elements that must be established.", "State what remains uncertain and seek qualified guidance for real cases."],
            "Using a fictional scenario, list the facts you would need before researching a possible legal issue. Find an authoritative source and explain why this is not a substitute for legal advice."),
        "investigation" => new(
            ["On arrival, prioritize safety and protect the scene from unnecessary access.", "Make a preliminary record of the scene and note who enters or changes it.", "Collect relevant items methodically, package them separately as required, and document each transfer.", "Compare observations with other evidence and report limits; do not claim evidence proves more than it can."],
            "Create a fictional evidence log with an item description, location, collector, time, packaging note, and transfer record. Explain how documentation supports later review."),
        "programming-1" => new(
            ["Requirement: calculate the total cost of several items. Identify the input prices and expected output.", "Use a variable to keep a running total and a loop to process each price.", "Validate that each price is a reasonable non-negative number before adding it.", "Test an empty list, one item, several items, and an invalid value; compare each output with the expected result."],
            "Outline a small program that converts a number of minutes into hours and remaining minutes. Give normal, boundary, and invalid test cases."),
        "discrete-math" => new(
            ["Let P mean 'the user entered a valid password' and Q mean 'the account is active.'", "A rule allowing access only when both are true is represented by P AND Q.", "Evaluate the four true/false combinations to see exactly when access is allowed.", "For a network map, represent devices as vertices and connections as edges; use the graph to reason about reachability."],
            "Write a true/false rule for access to a school resource and make its truth table. Then describe a small real-world relationship as a graph."),
        "computer-systems" => new(
            ["A computer becomes slow after several applications are opened.", "Describe the symptom and check observable factors such as active programs and available memory.", "Change one variable at a time, then observe whether performance changes.", "Record the result and reverse a change if it causes a new problem; avoid guessing about a component without evidence."],
            "For a fictional computer problem, write a safe troubleshooting sequence that checks one likely cause at a time and records the outcome."),
        "political-science" => new(
            ["A local community asks for safer pedestrian crossings near a school.", "Identify the public issue, groups affected, relevant government institutions, and the authority each one has.", "Gather reliable information about the problem and possible policy responses.", "Compare alternatives by their likely effects, constraints, and who benefits or bears costs."],
            "Choose a local public issue. Map the institutions and groups involved, then list the evidence needed before recommending a policy."),
        "government-politics" => new(
            ["A proposed local rule is discussed at a public consultation.", "Find the responsible local body and confirm its legal authority using an official source.", "Identify how residents can participate and which groups may be affected.", "Separate the proposal, official decision, and personal opinion when explaining what happened."],
            "Choose one public service issue and identify the office responsible, its authority, who is affected, and one lawful way residents can participate."),
        "political-theory" => new(
            ["Consider a policy that restricts access to a public space for safety reasons.", "State the policy's claim and the reasons offered in support of it.", "Identify the values and assumptions involved, such as safety, liberty, equality, or public order.", "Present a different viewpoint fairly, then compare both arguments using consistent criteria."],
            "Compare two possible positions on a fictional public policy. Give each view's main claim, reason, assumption, and one limitation without caricaturing either side."),
        "constitution" => new(
            ["A question asks which branch has authority over a public action.", "Locate the relevant article and section in the official Constitution.", "Read the text in context and identify the institution or right it describes.", "Distinguish what the text says from later laws, court interpretations, and the facts of a real case."],
            "Use the official Constitution to locate one provision about a government branch or individual right. Summarize it in your own words and note what further legal context may be needed."),
        "intro-psychology" => new(
            ["A student says one study habit improved their quiz score.", "Treat this as an observation that may generate a question, not proof that the habit caused the change.", "Ask how the behavior and outcome were measured, what other factors could matter, and whether the observation can be checked systematically.", "State a cautious conclusion that matches the available evidence."],
            "Choose a common claim about behavior. Turn it into a testable question and identify one type of evidence and one limitation a researcher should consider."),
        "general-psychology" => new(
            ["A learner remembers a route better after drawing it than after reading a list of turns.", "Describe the behavior without labeling the learner's personality.", "Connect it to a possible process such as memory or perception, while considering the learner's experience and context.", "Suggest another observation that could help distinguish between explanations."],
            "Pick one everyday example related to memory, learning, emotion, or perception. Explain it with a concept and identify why one example cannot describe everyone."),
        "psych-statistics" => new(
            ["Scores for five learners are 60, 70, 70, 80, and 100.", "Sort the values and calculate the mean: 380 divided by 5 equals 76; the median is 70.", "Notice that the high score raises the mean, so reporting only the mean hides some variation.", "If two measures move together, describe the association but do not claim one caused the other without a suitable research design."],
            "Create a small set of five fictional scores. Calculate its mean and median, describe its spread, and explain what conclusions the data cannot support."),
        "biological-psychology" => new(
            ["A person notices a sudden sound and turns toward it.", "Describe the observable response and the sensory information involved.", "Use a basic nervous-system explanation to trace how signals are received and processed.", "Remember that biological processes interact with learning and context; the example alone does not explain every behavior."],
            "Draw a simple flow diagram showing how a sensory signal could lead to a response. Label what is known and what extra evidence would be needed to explain a complex behavior."),
        "accounting-standards" => new(
            ["A company must decide how to report a transaction in its financial statements.", "Identify the facts and the reporting question, such as recognition, measurement, presentation, or disclosure.", "Locate the relevant accounting requirement and note the reporting framework that applies.", "Document the judgment, evidence, and treatment so another reader can understand the decision."],
            "Use a fictional transaction to list the questions an accountant should resolve before recording it. Identify why the applicable reporting framework and current local requirements matter."),
        "managerial-economics" => new(
            ["A small business has a limited budget and must choose between two equipment options.", "Estimate relevant costs, expected benefits, capacity, and constraints for each option.", "Identify the trade-off: choosing one option means giving up some benefits of the other.", "Compare alternatives using stated assumptions, then explain what new information could change the decision."],
            "Compare two ways a small organization could use a limited budget. State the opportunity cost, assumptions, and information that would help make a better choice."),
        _ => new(
            [$"Identify the situation related to {title}.", $"List the information needed to understand the situation and connect it to {focus}.", "Choose a suitable concept or method and apply it step by step.", "Check the result against the evidence and state any remaining limitation."],
            $"Create a realistic example of {title}. Apply one idea from the notes and explain the steps and evidence behind your conclusion.")
    };

    private static IReadOnlyList<RoadmapReference> GetLessonReferences(string id) => id switch
    {
        "accounting-fundamentals" => [new("OpenStax — Explain the Importance of Accounting", "https://openstax.org/books/principles-financial-accounting/pages/1-1-explain-the-importance-of-accounting-and-distinguish-between-financial-and-managerial-accounting")],
        "accounting-principles" => [new("OpenStax — Accounting Principles and Concepts", "https://openstax.org/books/principles-financial-accounting/pages/3-1-describe-principles-assumptions-and-concepts-of-accounting-and-their-relationship-to-financial-statements")],
        "business-mathematics" => [new("OpenStax — Understanding Percent", "https://openstax.org/books/contemporary-mathematics/pages/6-1-understanding-percent")],
        "computing-intro" => [new("GCFGlobal — Computer Basics", "https://edu.gcfglobal.org/en/computerbasics/")],
        "programming-fundamentals" or "programming-1" => [new("MDN — Learn Web Development", "https://developer.mozilla.org/en-US/docs/Learn_web_development")],
        "professional-elective" => [new("MDN — Build Your First Website", "https://developer.mozilla.org/en-US/docs/Learn_web_development/Getting_started/Your_first_website")],
        "learners" => [new("OpenStax Psychology — Stages of Development", "https://openstax.org/books/psychology-2e/pages/9-3-stages-of-development")],
        "teaching-profession" or "learner-centered-teaching" => [new("DepEd Order No. 42, s. 2017 — Philippine Professional Standards for Teachers", "https://www.deped.gov.ph/2017/08/11/do-42-s-2017-national-adoption-and-implementation-of-the-philippine-professional-standards-for-teachers-2/")],
        "education-foundations" => [new("UNESCO — Education and the Sustainable Development Goals", "https://www.unesco.org/en/sustainable-development/education")],
        "business-intro" => [new("OpenStax — Learn the Basics of Business", "https://openstax.org/books/introduction-business-2e/pages/17-1-learn-the-basics-of-business")],
        "management" => [new("OpenStax — Principles of Management", "https://openstax.org/books/principles-management/pages/1-introduction")],
        "financial-accounting" => [new("OpenStax — Accounting and Financial Reporting", "https://openstax.org/books/principles-financial-accounting/pages/1-1-explain-the-importance-of-accounting-and-distinguish-between-financial-and-managerial-accounting")],
        "communication-intro" => [new("University of Minnesota — Defining Communication", "https://open.lib.umn.edu/commpractice/chapter/defining-communication/")],
        "communication-theory" => [new("University of Minnesota — Two Basic Theories of Communication", "https://open.lib.umn.edu/commpractice/chapter/two-basic-theories-of-communication/")],
        "mass-communication" => [new("UNESCO — Media and Information Literacy Curriculum", "https://www.unesco.org/mil4teachers/en/curriculum")],
        "writing-communication" => [new("Purdue OWL — Tone, Mood, and Audience", "https://owl.purdue.edu/owl/general_writing/writing_style/diction/tone_mood_audience.html")],
        "criminology-intro" => [new("National Institute of Justice — Crime Prevention and Control Research", "https://nij.ojp.gov/about/nij-research-portfolios")],
        "justice-system" => [new("Office of the Ombudsman — Five Pillars of the Criminal Justice System", "https://www.ombudsman.gov.ph/UNDP4/wp-content/uploads/2013/02/1st-to-4th-Yr-exemplars.pdf")],
        "crime-and-law" => [new("LawPhil — Revised Penal Code (check later amendments and current authorities)", "https://lawphil.net/statutes/acts/act1930/act_3815_1930.html")],
        "investigation" => [new("National Institute of Justice — Crime Scene Investigation Guide", "https://nij.ojp.gov/library/publications/crime-scene-investigation-guide-law-enforcement")],
        "discrete-math" => [new("MIT OpenCourseWare — Mathematics for Computer Science", "https://ocw.mit.edu/courses/6-042j-mathematics-for-computer-science-fall-2010/")],
        "computer-systems" => [new("OpenStax — Management Information Systems", "https://openstax.org/books/introduction-business-2e/pages/13-3-management-information-systems")],
        "political-science" or "political-theory" => [new("OpenStax — Introduction to Political Science", "https://openstax.org/books/introduction-political-science/pages/1-introduction")],
        "government-politics" or "constitution" => [new("Official Gazette — 1987 Constitution of the Philippines", "https://officialgazette.gov.ph/constitutions/1987-constitution/")],
        "intro-psychology" => [new("OpenStax Psychology — What Is Psychology?", "https://openstax.org/books/psychology-2e/pages/1-1-what-is-psychology")],
        "general-psychology" => [new("OpenStax Psychology — Contemporary Psychology", "https://openstax.org/books/psychology-2e/pages/1-3-contemporary-psychology")],
        "psych-statistics" => [new("OpenStax Introductory Statistics — Correlation and Regression", "https://openstax.org/books/introductory-statistics-2e/pages/12-introduction")],
        "biological-psychology" => [new("OpenStax Psychology — Cells of the Nervous System", "https://openstax.org/books/psychology-2e/pages/3-2-cells-of-the-nervous-system")],
        "accounting-standards" => [new("IFRS Foundation — Conceptual Framework", "https://www.ifrs.org/issued-standards/list-of-standards/conceptual-framework/")],
        "managerial-economics" => [new("OpenStax — Principles of Economics", "https://openstax.org/books/principles-economics-3e/pages/1-introduction")],
        _ => []
    };

    private static RoadmapQuestion Q(
        string prompt,
        string correct,
        string incorrectOne,
        string incorrectTwo,
        int correctOption,
        string explanation = "Review the lesson notes and apply the key idea to the question.")
    {
        var options = new string[3];
        var answerIndex = (correctOption + prompt.Aggregate(0, (total, character) => total + character)) % options.Length;
        options[answerIndex] = correct;
        var incorrect = new[] { incorrectOne, incorrectTwo };
        var incorrectIndex = 0;
        for (var i = 0; i < options.Length; i++)
        {
            if (i != answerIndex)
            {
                options[i] = incorrect[incorrectIndex++];
            }
        }

        return new RoadmapQuestion(prompt, options, answerIndex, explanation);
    }
}
