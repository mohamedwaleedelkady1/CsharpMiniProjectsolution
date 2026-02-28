using System;
using System.Collections.Generic;
using System.IO;


namespace ExamSystem
{
    #region Question Hierarchy
    public abstract class Question : ICloneable, IComparable<Question>
    {
        public string Header { get; set; }
        public string Body { get; set; }
        public int Marks { get; set; }

        protected Question() { }
        protected Question(string header, string body, int marks) : this()
        {
            Header = header;
            Body = body;
            Marks = marks;
        }

        public abstract void Display();
        public abstract object Clone();

        public int CompareTo(Question other) => Marks.CompareTo(other?.Marks);

        public override string ToString() =>
            $"[{GetType().Name}] Header: {Header} | Body: {Body} | Marks: {Marks}";

        public override bool Equals(object obj) =>
            obj is Question q && Header == q.Header && Body == q.Body;

        public override int GetHashCode() => HashCode.Combine(Header, Body);
    } 
    #endregion

    #region True or False
    public class TrueFalseQuestion : Question
    {
        public bool CorrectAnswer { get; set; }

        public TrueFalseQuestion() { }
        public TrueFalseQuestion(string header, string body, int marks, bool correctAnswer)
            : base(header, body, marks) => CorrectAnswer = correctAnswer;

        public override void Display()
        {
            Console.WriteLine($"\n[True/False] {Header}");
            Console.WriteLine($"  {Body}");
            Console.WriteLine("  Options: True / False");
        }

        public override object Clone() =>
            new TrueFalseQuestion(Header, Body, Marks, CorrectAnswer);

        public override string ToString() =>
            base.ToString() + $" | Answer: {CorrectAnswer}";
    } 
    #endregion

    #region Choose One
    public class ChooseOneQuestion : Question
    {
        public List<string> Options { get; set; } = new();
        public int CorrectIndex { get; set; }

        public ChooseOneQuestion() { }
        public ChooseOneQuestion(string header, string body, int marks,
                                 List<string> options, int correctIndex)
            : base(header, body, marks)
        {
            Options = options;
            CorrectIndex = correctIndex;
        }

        public override void Display()
        {
            Console.WriteLine($"\n[Choose One] {Header}");
            Console.WriteLine($"  {Body}");
            for (int i = 0; i < Options.Count; i++)
                Console.WriteLine($"    {i + 1}. {Options[i]}");
        }

        public override object Clone() =>
            new ChooseOneQuestion(Header, Body, Marks, new List<string>(Options), CorrectIndex);

        public override string ToString() =>
            base.ToString() + $" | Answer: {Options[CorrectIndex]}";
    } 
    #endregion

    #region Choose All
    public class ChooseAllQuestion : Question
    {
        public List<string> Options { get; set; } = new();
        public List<int> CorrectIndices { get; set; } = new();

        public ChooseAllQuestion() { }
        public ChooseAllQuestion(string header, string body, int marks,
                                 List<string> options, List<int> correctIndices)
            : base(header, body, marks)
        {
            Options = options;
            CorrectIndices = correctIndices;
        }

        public override void Display()
        {
            Console.WriteLine($"\n[Choose All] {Header}");
            Console.WriteLine($"  {Body}");
            for (int i = 0; i < Options.Count; i++)
                Console.WriteLine($"    {i + 1}. {Options[i]}");
        }

        public override object Clone() =>
            new ChooseAllQuestion(Header, Body, Marks,
                                  new List<string>(Options), new List<int>(CorrectIndices));

        public override string ToString() =>
            base.ToString() + $" | Answers: {string.Join(", ", CorrectIndices.ConvertAll(i => Options[i]))}";
    } 
    #endregion

    #region QUESTION LIST  (inherits List<Question>, logs to file)
    public class QuestionList : List<Question>
    {
        private readonly string _filePath;

        public QuestionList(string filePath)
        {
            _filePath = filePath;
            File.WriteAllText(_filePath, $"=== Question List: {filePath} ===\n");
        }

        public new void Add(Question question)
        {
            base.Add(question);
            using StreamWriter writer = File.AppendText(_filePath);
            writer.WriteLine(question.ToString());
        }
    } 
    #endregion

    #region Answer & Answer List
    public class Answer : ICloneable
    {
        public Question Question { get; set; }
        public object UserAnswer { get; set; }

        public Answer(Question question, object userAnswer)
        {
            Question = question;
            UserAnswer = userAnswer;
        }

        public object Clone() => new Answer((Question)Question.Clone(), UserAnswer);

        public override string ToString() =>
            $"Q: {Question.Body} | Your Answer: {UserAnswer}";
    }

    public class AnswerList : List<Answer>
    {
        public void Add(Question question, object userAnswer) =>
            Add(new Answer(question, userAnswer));
    } 
    #endregion

    #region Subject
    public class Subject : ICloneable
    {
        public string Name { get; set; }
        public string Code { get; set; }

        public Subject(string name, string code) { Name = name; Code = code; }

        public object Clone() => new Subject(Name, Code);

        public override string ToString() => $"{Code} - {Name}";
    } 
    #endregion

    #region Exam mode + Delegate + Event Args
    public enum ExamMode { Starting, Queued, Finished }

    public class ExamStartedEventArgs : EventArgs
    {
        public string SubjectName { get; }
        public ExamStartedEventArgs(string subjectName) => SubjectName = subjectName;
    }

    public delegate void ExamStartedEventHandler(object sender, ExamStartedEventArgs e); 
    #endregion

    #region Exam Hierarchy
    public abstract class Exam : ICloneable, IComparable<Exam>
    {
        public Subject Subject { get; set; }
        public int Time { get; set; }
        public QuestionList Questions { get; set; }
        public ExamMode Mode { get; private set; } = ExamMode.Queued;

        protected Dictionary<Question, object> AnswerKey { get; } = new();

        public event ExamStartedEventHandler ExamStarted;

        protected Exam() { }
        protected Exam(Subject subject, int time, QuestionList questions) : this()
        {
            Subject = subject;
            Time = time;
            Questions = questions;

            foreach (var q in questions)
            {
                object ans = q switch
                {
                    TrueFalseQuestion tf => tf.CorrectAnswer,
                    ChooseOneQuestion co => co.CorrectIndex,
                    ChooseAllQuestion ca => ca.CorrectIndices,
                    _ => null
                };
                AnswerKey[q] = ans;
            }
        }

        public void SetMode(ExamMode mode)
        {
            Mode = mode;
            if (mode == ExamMode.Starting)
                ExamStarted?.Invoke(this, new ExamStartedEventArgs(Subject?.Name ?? "Unknown"));
        }

        public abstract void ShowExam(AnswerList answers = null);
        public abstract object Clone();

        public int CompareTo(Exam other) => Time.CompareTo(other?.Time);

        public override string ToString() =>
            $"[{GetType().Name}] Subject: {Subject} | Time: {Time} min | Mode: {Mode}";

        public override bool Equals(object obj) =>
            obj is Exam e && Subject?.Name == e.Subject?.Name && Time == e.Time;

        public override int GetHashCode() => HashCode.Combine(Subject?.Name, Time);
    } 
    #endregion

    #region Practice Exam
    public class PracticeExam : Exam
    {
        public PracticeExam() { }
        public PracticeExam(Subject subject, int time, QuestionList questions)
            : base(subject, time, questions) { }

        public override void ShowExam(AnswerList answers = null)
        {
            Console.WriteLine($"\n{"─",50}");
            Console.WriteLine($"  PRACTICE EXAM – {Subject}  |  Time: {Time} min");
            Console.WriteLine($"{"─",50}");

            int score = 0, total = 0;

            foreach (var q in Questions)
            {
                q.Display();
                total += q.Marks;

                string correct = q switch
                {
                    TrueFalseQuestion tf => tf.CorrectAnswer.ToString(),
                    ChooseOneQuestion co => co.Options[co.CorrectIndex],
                    ChooseAllQuestion ca =>
                        string.Join(", ", ca.CorrectIndices.ConvertAll(i => ca.Options[i])),
                    _ => "N/A"
                };

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  ✔ Correct Answer: {correct}  (+{q.Marks} marks)");
                Console.ResetColor();

                if (answers != null)
                {
                    var ans = answers.Find(a => a.Question.Equals(q));
                    if (ans != null)
                    {
                        bool isCorrect = AnswerKey.TryGetValue(q, out var key) &&
                                         key?.ToString() == ans.UserAnswer?.ToString();
                        if (isCorrect) score += q.Marks;
                        Console.WriteLine($"  Your answer: {ans.UserAnswer} – {(isCorrect ? "Correct ✓" : "Wrong ✗")}");
                    }
                }
            }

            if (answers != null)
                Console.WriteLine($"\n  Score: {score}/{total}");
        }

        public override object Clone() =>
            new PracticeExam((Subject)Subject.Clone(), Time, Questions);
    } 
    #endregion

    #region Final Exam
    public class FinalExam : Exam
    {
        public FinalExam() { }
        public FinalExam(Subject subject, int time, QuestionList questions)
            : base(subject, time, questions) { }

        public override void ShowExam(AnswerList answers = null)
        {
            Console.WriteLine($"\n{"─",50}");
            Console.WriteLine($"  FINAL EXAM – {Subject}  |  Time: {Time} min");
            Console.WriteLine($"{"─",50}");

            foreach (var q in Questions)
            {
                q.Display();
                if (answers != null)
                {
                    var ans = answers.Find(a => a.Question.Equals(q));
                    if (ans != null)
                        Console.WriteLine($"  Your answer: {ans.UserAnswer}");
                }
            }

            Console.WriteLine("\n  Exam submitted. Results will be announced later.");
        }

        public override object Clone() =>
            new FinalExam((Subject)Subject.Clone(), Time, Questions);
    } 
    #endregion

    #region Student
    public class Student : ICloneable, IComparable<Student>
    {
        public string Name { get; set; }
        public string Id { get; set; }
        public string Subject { get; set; }

        public Student(string name, string id, string subject)
        {
            Name = name;
            Id = id;
            Subject = subject;
        }

        public void RegisterForExam(Exam exam) =>
            exam.ExamStarted += OnExamStarted;

        private void OnExamStarted(object sender, ExamStartedEventArgs e)
        {
            if (e.SubjectName == Subject)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"  📢 Notification ➜ Student {Name} ({Id}): " +
                                  $"Your exam for '{e.SubjectName}' has started!");
                Console.ResetColor();
            }
        }

        public object Clone() => new Student(Name, Id, Subject);

        public int CompareTo(Student other) =>
            string.Compare(Name, other?.Name, StringComparison.OrdinalIgnoreCase);

        public override string ToString() => $"Student: {Name} | ID: {Id} | Subject: {Subject}";

        public override bool Equals(object obj) => obj is Student s && Id == s.Id;

        public override int GetHashCode() => HashCode.Combine(Id);
    } 
    #endregion

    //  PROGRAM ENTRY POINT
    class Program
    {
        static void Main()
        {
            Console.ReadKey();
            Console.WriteLine("============================================================");
            Console.WriteLine("                  EXAM SYSTEM – DEMO                       ");
            Console.WriteLine("============================================================\n");

            // 1. Build Question Lists (each logs to its own file)
            var mathQuestions = new QuestionList("math_questions.log");
            mathQuestions.Add(new TrueFalseQuestion(
                "Q1", "The square root of 144 is 12.", 5, true));
            mathQuestions.Add(new ChooseOneQuestion(
                "Q2", "What is 7 × 8?", 10,
                new List<string> { "54", "56", "58", "60" }, 1));
            mathQuestions.Add(new ChooseAllQuestion(
                "Q3", "Which of the following is not prime number?", 15,
                new List<string> { "2", "4", "7", "11" },
                new List<int> { 1 }));

            var csQuestions = new QuestionList("cs_questions.log");
            csQuestions.Add(new TrueFalseQuestion(
                "Q1", "C# is a compiled language.", 5, true));
            csQuestions.Add(new ChooseOneQuestion(
                "Q2", "Which keyword is used for inheritance in C#?", 10,
                new List<string> { "implements", "extends", ":", "inherits" }, 2));

            Console.WriteLine("✔ Question lists logged to math_questions.log & cs_questions.log\n");

            // 2. Create Subjects & Exams
            var mathSubject = new Subject("Mathematics", "MATH101");
            var csSubject = new Subject("Computer Science", "CS201");
            var practiceExam = new PracticeExam(mathSubject, 30, mathQuestions);
            var finalExam = new FinalExam(csSubject, 90, csQuestions);

            // 3. Register Students (subscribe to ExamStarted event)
            var students = new List<Student>
            {
                new Student("Mohamed",   "S001", "Mathematics"),
                new Student("Ali",     "S002", "Mathematics"),
                new Student("Waleed", "S003", "Computer Science"),
            };

            foreach (var student in students)
            {
                student.RegisterForExam(practiceExam);
                student.RegisterForExam(finalExam);
            }

            // 4. User selects exam type
            Console.WriteLine("Available Exam Types:");
            Console.WriteLine("  1. Practice Exam (Math)");
            Console.WriteLine("  2. Final Exam (CS)");
            Console.Write("\nSelect exam type (1/2): ");
            string choice = Console.ReadLine()?.Trim();

            Exam selectedExam = choice == "1" ? practiceExam : (Exam)finalExam;

            // 5. Set mode to Starting → triggers student notifications
            Console.WriteLine("\n--- Setting exam mode to STARTING ---");
            selectedExam.SetMode(ExamMode.Starting);

            // 6. Display exam
            Console.WriteLine("\n--- Displaying Exam ---");
            selectedExam.ShowExam();

            // 7. Collect answers (Practice Exam only)
            if (selectedExam is PracticeExam pe)
            {
                Console.WriteLine("\n--- Answer the Questions ---");
                var answers = new AnswerList();

                foreach (var q in pe.Questions)
                {
                    q.Display();
                    Console.Write("  Your answer: ");
                    string input = Console.ReadLine()?.Trim();

                    object answer = q switch
                    {
                        TrueFalseQuestion => input?.ToLower() == "true",
                        ChooseOneQuestion => int.TryParse(input, out int idx) ? idx - 1 : 0,
                        ChooseAllQuestion => ParseMultiple(input),
                        _ => input
                    };
                    answers.Add(q, answer);
                }

                Console.WriteLine("\n--- Results ---");
                pe.ShowExam(answers);
            }

            // 8. Finish
            selectedExam.SetMode(ExamMode.Finished);
            Console.WriteLine($"\n✔ Exam finished. Final state: {selectedExam}");

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        static List<int> ParseMultiple(string input)
        {
            var result = new List<int>();
            if (input == null) return result;
            foreach (var part in input.Split(','))
                if (int.TryParse(part.Trim(), out int n))
                    result.Add(n - 1);
            return result;
        }
    }
}

