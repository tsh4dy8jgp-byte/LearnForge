using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace LearnForge.Core;

public static partial class ContentEngine
{
    public const int MaxSourceBytes = 2_000_000;
    public static Compilation Compile(string source)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
        try
        {
            if (Encoding.UTF8.GetByteCount(source) > MaxSourceBytes) throw new InvalidOperationException("Pack source exceeds 2 MB.");
            var root = JsonNode.Parse(source, documentOptions: new JsonDocumentOptions { MaxDepth = 32 }) as JsonObject
                ?? throw new InvalidOperationException("A pack must be a JSON object.");
            var templates = root["templates"] as JsonObject ?? new JsonObject();
            var node = Expand(root["pack"] ?? root, templates, new JsonObject(), 0, new ExpansionBudget());
            // A direct pack has no "format" property (unknown properties are rejected), so its presence selects a compact source.
            if (node is JsonObject compact && compact.ContainsKey("format"))
            {
                var format = compact["format"] is JsonValue value && value.TryGetValue<string>(out var name) ? name : null;
                if (format != ExamSourceAdapter.Format) throw new InvalidOperationException($"Unknown source format '{format}'. Supported: {ExamSourceAdapter.Format}.");
                var exam = compact.Deserialize<ExamSource>(Json.Options) ?? throw new JsonException("Missing exam source.");
                var conversion = new List<Diagnostic>();
                var converted = ExamSourceAdapter.ToPack(exam, conversion);
                return converted is null ? new(null, conversion.ToArray(), hash) : new(converted, Validate(converted), hash);
            }
            var pack = node!.Deserialize<Pack>(Json.Options) ?? throw new JsonException("Missing pack.");
            if (pack.Profile == ProductProfile.Course && node is JsonObject body && !body.ContainsKey("goal"))
                pack = pack with { Goal = CourseGoal.Completion };
            if (pack.Profile == ProductProfile.Flashcards && node is JsonObject cards && !cards.ContainsKey("goal"))
                pack = pack with { Goal = CourseGoal.Review };
            var errors = Validate(pack);
            return new(pack, errors, hash);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or ArgumentException or NullReferenceException)
        {
            return new(null, [new("LF001", "$", e is JsonException j ? $"{j.Message}" : e.Message)], hash);
        }
    }

    private static JsonNode? Expand(JsonNode? node, JsonObject templates, JsonObject values, int depth, ExpansionBudget budget)
    {
        if (++budget.Nodes > 100_000) throw new InvalidOperationException("Template expansion exceeds the node budget.");
        if (depth > 24) throw new InvalidOperationException("Template expansion depth exceeded; check recursive $use references.");
        if (node is JsonObject obj)
        {
            if (obj["$use"] is JsonValue use)
            {
                var name = use.GetValue<string>();
                if (templates[name] is not { } template) throw new InvalidOperationException($"Unknown template '{name}'.");
                var args = new JsonObject();
                foreach (var pair in values) args[pair.Key] = pair.Value?.DeepClone();
                if (obj["values"] is JsonObject supplied)
                    foreach (var pair in supplied) args[pair.Key] = Expand(pair.Value, templates, values, depth + 1, budget);
                return Expand(template, templates, args, depth + 1, budget);
            }
            var result = new JsonObject();
            foreach (var pair in obj) result[pair.Key] = Expand(pair.Value, templates, values, depth + 1, budget);
            return result;
        }
        if (node is JsonArray array) return new JsonArray(array.Select(n => Expand(n, templates, values, depth + 1, budget)).ToArray());
        if (node is JsonValue scalar && scalar.TryGetValue<string>(out var text))
        {
            budget.Characters += text.Length;
            if (budget.Characters > 4_000_000) throw new InvalidOperationException("Template expansion exceeds the text budget.");
            var matches = Variable().Matches(text);
            if (matches.Count == 1 && matches[0].Value.Length == text.Length)
            {
                if (Escaped(matches[0])) return JsonValue.Create(text[1..]);
                var key = matches[0].Groups[1].Value;
                var replacement = values[key] ?? throw new InvalidOperationException($"Missing template value '{key}'.");
                budget.Characters += replacement.ToJsonString().Length;
                if (budget.Characters > 4_000_000) throw new InvalidOperationException("Template expansion exceeds the text budget.");
                return replacement.DeepClone();
            }
            return JsonValue.Create(Variable().Replace(text, m =>
            {
                if (Escaped(m)) return m.Value[1..];
                var value = values[m.Groups[1].Value]?.ToString()
                    ?? throw new InvalidOperationException($"Missing template value '{m.Groups[1].Value}'.");
                budget.Characters += value.Length;
                if (budget.Characters > 4_000_000) throw new InvalidOperationException("Template expansion exceeds the text budget.");
                return value;
            }));
        }
        return node?.DeepClone();
    }

    // Writes a compiled pack as source again: literal braces need their escape back, or they would read as template variables.
    public static string ToSource(Pack pack) => Variable().Replace(Json.Write(pack), m => @"\\" + m.Value);

    // A backslash keeps the braces: \{{ ds }} is shown as {{ ds }}, which lesson code often needs.
    private static bool Escaped(Match match) => match.Value[0] == '\\';

    [GeneratedRegex(@"\\?\{\{\s*([a-zA-Z0-9_]+)\s*\}\}")]
    private static partial Regex Variable();
    [GeneratedRegex(@"^[a-z0-9][a-z0-9._-]{0,99}$")]
    private static partial Regex Identifier();

    public static Diagnostic[] Validate(Pack p)
    {
        var errors = new List<Diagnostic>();
        void Error(string path, string message) => errors.Add(new("LF100", path, message));
        void Ids(string path, IEnumerable<string> ids)
        {
            var seen = new HashSet<string>();
            foreach (var id in ids)
                if (string.IsNullOrWhiteSpace(id) || !Identifier().IsMatch(id) || !seen.Add(id)) Error(path, $"Invalid or duplicate ID '{id}'.");
        }
        if (p.SchemaVersion != 1) Error("schemaVersion", "Only schema version 1 is supported.");
        Ids("id", [p.Id]);
        if (!Version.TryParse(p.Version, out _)) Error("version", "Use a numeric release version, e.g. 1.0.0.");
        if (string.IsNullOrWhiteSpace(p.Title) || string.IsNullOrWhiteSpace(p.License)) Error("title", "Title and license are required.");
        var features = p.Features;
        var questionsEnabled = features.Practice || features.Assessments;
        if (!Enum.IsDefined(p.Profile)) Error("profile", "Profile must be course, exam, hybrid or flashcards.");
        if (!features.Lessons && !questionsEnabled && !features.Flashcards) Error("capabilities", "Enable lessons, practice, assessments or flashcards.");
        if (features.Flashcards != (p.Decks.Length > 0)) Error("flashcardDecks", "Flashcard content and the flashcards capability must agree.");
        if (p.Goal == CourseGoal.Review && !features.Flashcards) Error("goal", "A review goal requires flashcards.");
        Ids("flashcardDecks", p.Decks.Select(d => d.Id));
        var cardIds = new HashSet<string>();
        var noteCount = 0;
        var unitCount = 0;
        foreach (var deck in p.Decks)
        {
            if (string.IsNullOrWhiteSpace(deck.Title) || deck.Notes.Length == 0) Error(deck.Id, "A flashcard deck needs a title and notes.");
            Ids(deck.Id, deck.Notes.Select(n => n.Id));
            foreach (var note in deck.Notes)
            {
                var path = $"flashcardDecks/{deck.Id}/{note.Id}";
                noteCount++;
                if (!Enum.IsDefined(note.Kind)) Error(path, "Unsupported flashcard kind.");
                if (note.ObjectiveIds.Length == 0 || note.ObjectiveIds.Distinct().Count() != note.ObjectiveIds.Length ||
                    note.ObjectiveIds.Any(id => !p.Objectives.Any(o => o.Id == id))) Error(path, "Flashcard objectives must resolve and be distinct.");
                if (string.IsNullOrWhiteSpace(note.Explanation)) Error(path, "A flashcard requires an explanation.");
                if (!Flashcards.Languages.Contains(note.Language)) Error(path, $"Unsupported flashcard language. Use {Flashcards.LanguageList}.");
                if ((note.Tags ?? []).Any(t => !Identifier().IsMatch(t))) Error(path, "Tags must use stable lowercase identifiers.");
                foreach (var source in note.Sources ?? [])
                    if (string.IsNullOrWhiteSpace(source.Title) || !Uri.TryCreate(source.Url, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
                        Error(path, "Sources need titles and absolute HTTP(S) URLs.");
                var valid = note.Kind == FlashcardKind.Cloze
                    ? note.Front is null && note.Back is null && note.Text is not null && Flashcards.ValidCloze(note.Text)
                    : note.Text is null && !string.IsNullOrWhiteSpace(note.Front) && !string.IsNullOrWhiteSpace(note.Back);
                if (!valid) Error(path, "Basic/reversible notes need front and back only; cloze notes need valid {{c1::answer::hint}} text only.");
                else
                {
                    var units = Flashcards.Expand(new FlashcardDeck(deck.Id, deck.Title, [note]));
                    unitCount += units.Length;
                    cardIds.UnionWith(units.Select(u => u.Id));
                }
            }
        }
        if (noteCount > 2000 || unitCount > 5000) Error("flashcardDecks", "Limit packs to 2000 notes and 5000 expanded cards.");
        if (p.Objectives.Length is < 1 or > 200 || p.Questions.Length > 2000 || p.Lessons.Length > 500)
            Error("pack", "Require 1–200 objectives, at most 2000 questions and at most 500 lessons.");
        if (features.Lessons != (p.Lessons.Length > 0)) Error("lessons", features.Lessons
            ? "The lessons capability requires at least one lesson." : "Remove lessons or enable the lessons capability.");
        if (questionsEnabled != (p.Questions.Length > 0)) Error("questions", questionsEnabled
            ? "Practice or assessments require at least one question." : "Remove questions or enable practice or assessments.");
        // A cross-check belongs to its interchange, not to a session, so a pack with nothing else needs no blueprint.
        // In a completion course the same holds for the questions that lessons show.
        var inLessons = p.Goal == CourseGoal.Completion ? p.LessonQuestions() : new HashSet<string>();
        var sessionless = !features.Assessments && p.Questions.Length > 0 && p.Questions.All(q => q.Kind == QuestionKind.CrossCheck || inLessons.Contains(q.Id));
        var crossCheckObjectives = p.CrossCheckObjectives();
        var planned = p.PlannedStops();
        if (!questionsEnabled && (p.Blueprints.Length > 0 || p.Scenarios.Length > 0))
            Error("capabilities", "Blueprints and scenarios require practice or assessments.");
        if (p.Goal == CourseGoal.Completion && !features.Lessons) Error("goal", "A completion goal requires lessons.");
        if (p.Goal == CourseGoal.Readiness && !features.Assessments) Error("goal", "A readiness goal requires assessments.");
        if (p.Goal == CourseGoal.Mastery && !questionsEnabled) Error("goal", "A mastery goal requires practice or assessments.");
        Ids("objectives", p.Objectives.Select(o => o.Id));
        Ids("lessons", p.Lessons.Select(l => l.Id));
        Ids("questions", p.Questions.Select(q => q.Id));
        Ids("scenarios", p.Scenarios.Select(s => s.Id));
        Ids("blueprints", p.Blueprints.Select(b => b.Id));
        var objectiveIds = p.Objectives.Select(o => o.Id).ToHashSet();
        void References(string path, string[] ids)
        {
            if (ids.Length == 0 || ids.Distinct().Count() != ids.Length || ids.Any(id => !objectiveIds.Contains(id))) Error(path, "Objectives must be nonempty, distinct, and resolve in this pack.");
        }
        foreach (var objective in p.Objectives)
        {
            if (objective.Prerequisites.Any(id => !objectiveIds.Contains(id))) Error(objective.Id, "Unknown prerequisite.");
            var visiting = new HashSet<string>();
            var visited = new HashSet<string>();
            bool Cycle(string id)
            {
                if (visited.Contains(id)) return false;
                if (!visiting.Add(id)) return true;
                var found = p.Objectives.FirstOrDefault(o => o.Id == id);
                var result = found?.Prerequisites.Any(Cycle) == true;
                visiting.Remove(id); visited.Add(id); return result;
            }
            if (Cycle(objective.Id)) Error(objective.Id, "Prerequisite cycle.");
            if (objective.Summary is { } about && (string.IsNullOrWhiteSpace(about) || about.Length > 300)) Error(objective.Id, "An objective summary has 1–300 characters.");
            if (planned.Contains(objective.Id))
            {
                if (p.Lessons.Any(l => l.ObjectiveIds.Contains(objective.Id)) || p.Questions.Any(q => q.ObjectiveIds.Contains(objective.Id))
                    || p.Blueprints.Any(b => b.ObjectiveIds.Contains(objective.Id)) || p.Decks.Any(d => d.Notes.Any(n => n.ObjectiveIds.Contains(objective.Id))))
                    Error(objective.Id, "A stop on planned lines cannot have content yet. Remove planned from its line to open it.");
                continue;
            }
            if (objective.Prerequisites.Any(planned.Contains)) Error(objective.Id, "An available stop cannot depend on a planned one.");
            if (features.Lessons && !p.Lessons.Any(l => l.ObjectiveIds.Contains(objective.Id))) Error(objective.Id, "Objective has no teaching lesson.");
            if (questionsEnabled && !sessionless && !p.Questions.Any(q => q.ObjectiveIds.Contains(objective.Id))) Error(objective.Id, "Objective has no questions.");
        }
        if (p.Objectives.Length > 0 && p.Objectives.All(o => o.Optional)) Error("objectives", "At least one objective must be required.");
        if (p.Network is { } network) ValidateNetwork(p, network, Error);
        foreach (var l in p.Lessons)
        {
            if (l.Minutes is < 1 or > 600) Error(l.Id, "Lesson minutes must be 1–600.");
            if (l.Role is { } role && !Enum.IsDefined(role)) Error(l.Id, "A lesson's role is lab or exercises.");
            References(l.Id, l.ObjectiveIds);
            if (string.IsNullOrWhiteSpace(l.Title) || l.Blocks.Length == 0) Error(l.Id, "A lesson requires a title and blocks.");
            if (l.Blocks.Any(b => !Enum.IsDefined(b.Kind))) Error(l.Id, "Unsupported block. Use text, callout, example, code, table, question, recall, key, walk, flow, beside, stages, timeline or levels.");
            foreach (var b in l.Blocks)
            {
                ValidateSteps(l, b, Error);
                if (b.Kind is not (ContentBlockKind.Table or ContentBlockKind.Stages))
                {
                    if (b.Rows is not null) Error(l.Id, "Only table and stages blocks have rows.");
                    if (string.IsNullOrWhiteSpace(b.Text) && b.Kind is ContentBlockKind.Text or ContentBlockKind.Callout or ContentBlockKind.Example or ContentBlockKind.Code or ContentBlockKind.Key) Error(l.Id, "A block requires text.");
                    continue;
                }
                // The first row is the header. Cells are plain text; a body cell may be empty.
                if (b.Rows is not { Length: >= 2 and <= 41 } rows || rows[0].Length is < 2 or > 12 || rows.Any(r => r is null || r.Length != rows[0].Length)
                    || rows[0].Any(string.IsNullOrWhiteSpace) || rows.Any(r => r.Any(c => c is null || c.Length > 500)))
                    Error(l.Id, "A table block needs a header row and 1–40 body rows of 2–12 columns, the same width in every row, with nonblank headers and cells of at most 500 characters.");
            }
        }
        ValidateActivities(p, cardIds, Error);
        foreach (var q in p.Questions)
        {
            References(q.Id, q.ObjectiveIds);
            if (string.IsNullOrWhiteSpace(q.Prompt) || string.IsNullOrWhiteSpace(q.Explanation) || string.IsNullOrWhiteSpace(q.FamilyId)) Error(q.Id, "Prompt, explanation and family ID are required.");
            if (q.Weight <= 0 || q.Weight > 100) Error(q.Id, "Weight must be within (0, 100].");
            if (q.ScenarioId is { } sid && !p.Scenarios.Any(s => s.Id == sid)) Error(q.Id, "Unknown scenario.");
            Ids(q.Id + ".options", q.Options.Select(o => o.Id));
            Ids(q.Id + ".slots", q.Slots.Select(s => s.Id));
            var responseEntries = q.Kind switch
            {
                QuestionKind.Multiple => q.SelectCount,
                QuestionKind.Sequence => q.Options.Length,
                QuestionKind.Matching or QuestionKind.Dropdown or QuestionKind.CrossCheck => q.Slots.Length,
                _ => 0,
            };
            if (responseEntries > Grader.MaxResponseEntries)
                Error(q.Id, $"A correct response must fit within {Grader.MaxResponseEntries} selections or slots.");
            var options = q.Options.Select(o => o.Id).ToHashSet();
            if (q.Grading.Policy is not (ScoringPolicy.Exact or ScoringPolicy.Partial)) Error(q.Id, "Scoring policy must be exact or partial.");
            if (q.Kind is QuestionKind.Single or QuestionKind.Multiple or QuestionKind.Sequence)
            {
                if (q.Options.Length < 2 || q.Grading.Correct.Distinct().Count() != q.Grading.Correct.Length || q.Grading.Correct.Any(id => !options.Contains(id))) Error(q.Id, "Invalid option/key contract.");
                if (q.Kind == QuestionKind.Single && (q.SelectCount != 1 || q.Grading.Correct.Length != 1)) Error(q.Id, "Single choice needs one key and one selection.");
                if (q.Kind == QuestionKind.Multiple && (q.SelectCount < 2 || q.SelectCount >= q.Options.Length || q.SelectCount != q.Grading.Correct.Length)) Error(q.Id, "Select-N requires N keys and at least one distractor.");
                if (q.Kind == QuestionKind.Sequence && !options.SetEquals(q.Grading.Correct)) Error(q.Id, "Sequence key must be a complete permutation.");
                if (q.Order is { } order && (q.Kind != QuestionKind.Sequence || order.Mistakes.Count == 0 || order.Mistakes.Any(m => !options.Contains(m.Key) || string.IsNullOrWhiteSpace(m.Value.Title) || string.IsNullOrWhiteSpace(m.Value.Text))))
                    Error(q.Id, "Only sequence questions have an order, and its mistakes name known options with a title and text.");
                if (q.Slots.Length > 0 || q.Grading.Matches is { Count: > 0 }) Error(q.Id, "Choice and sequence questions cannot contain slots/matches.");
            }
            else if (q.Kind is QuestionKind.Matching or QuestionKind.Dropdown or QuestionKind.CrossCheck)
            {
                if (q.Slots.Length == 0 || q.Grading.Correct.Length > 0 || q.Grading.Matches is null || !q.Slots.Select(s => s.Id).ToHashSet().SetEquals(q.Grading.Matches.Keys)) Error(q.Id, "Every slot requires exactly one match key.");
                foreach (var slot in q.Slots)
                {
                    Ids(q.Id + "." + slot.Id, slot.Options.Select(o => o.Id));
                    var bank = q.Kind == QuestionKind.Matching ? q.Options : slot.Options;
                    if (bank.Length < 2 || !bank.Any(o => o.Id == q.Grading.Matches?.GetValueOrDefault(slot.Id))) Error(q.Id, "A slot key does not resolve in its option bank.");
                }
                if (q.Kind == QuestionKind.Matching && !q.Reuse && q.Grading.Matches is { } keys && keys.Values.Distinct().Count() != keys.Count) Error(q.Id, "Matching key reuses a token while reuse is disabled.");
            }
            else if (q.Kind is QuestionKind.Numeric or QuestionKind.CodeOutput or QuestionKind.ShortAnswer)
            {
                if (q.Options.Length > 0 || q.Slots.Length > 0 || q.SelectCount != 0 || q.Grading.Matches is { Count: > 0 }) Error(q.Id, "Typed-response questions cannot contain options, slots, matches or a selection count.");
                if (q.Grading.Policy != ScoringPolicy.Exact) Error(q.Id, "Typed-response questions use exact scoring.");
                if (q.Grading.Correct.Length is < 1 or > 20) Error(q.Id, "Typed-response questions need 1–20 accepted answers.");
                if (q.Kind == QuestionKind.Numeric)
                {
                    if (q.Grading.Correct.Any(key => !ResponseText.TryParseNumber(key, out _))) Error(q.Id, "Numeric keys must be invariant-culture numbers such as 4 or -2.5.");
                    if (q.Grading.Tolerance is < 0) Error(q.Id, "Numeric tolerance cannot be negative.");
                }
                else if (q.Kind == QuestionKind.ShortAnswer)
                {
                    var accepted = q.Grading.Correct.Select(key => ResponseText.NormalizeShortAnswer(key, q.Grading.IgnoreDiacritics == true)).ToArray();
                    if (q.Grading.Correct.Any(key => key.Length > ResponseText.MaxLength) || accepted.Any(key => key.Length == 0))
                        Error(q.Id, $"Accepted answers must be nonblank and at most {ResponseText.MaxLength} characters.");
                    else if (accepted.Distinct().Count() != accepted.Length) Error(q.Id, "Two accepted answers are the same once case, spacing, apostrophes and closing punctuation are ignored.");
                }
                else
                {
                    if (q.Grading.Correct.Any(key => key.Length > ResponseText.MaxLength || ResponseText.NormalizeOutput(key).Length == 0)) Error(q.Id, $"Accepted outputs must be nonblank and at most {ResponseText.MaxLength} characters.");
                    if (q.Code is not { } code || !Identifier().IsMatch(code.Language) || string.IsNullOrWhiteSpace(code.Source) || code.Source.Length > 20_000)
                        Error(q.Id, "Code-output questions need a program of at most 20,000 characters and a lowercase language ID.");
                }
            }
            else if (q.Kind is QuestionKind.CaseLab or QuestionKind.Writing)
            {
                if (q.Options.Length > 0 || q.Slots.Length > 0 || q.SelectCount != 0 || q.Grading.Correct.Length > 0 || q.Grading.Matches is { Count: > 0 })
                    Error(q.Id, "Case labs and writing questions keep their key in their own contents, not in options, slots or grading.");
                if (q.Kind == QuestionKind.CaseLab) ValidateLab(q, Error); else ValidateWriting(q, Error);
            }
            else Error(q.Id, $"Unsupported question kind '{q.Kind}'.");
            if (q.Code is not null && q.Kind is not (QuestionKind.CodeOutput or QuestionKind.Single or QuestionKind.Multiple or QuestionKind.Matching or QuestionKind.Dropdown))
                Error(q.Id, "Only code-output, choice, matching and dropdown questions carry a code exhibit.");
            else if (q.Kind != QuestionKind.CodeOutput && q.Code is { } exhibit
                && (!Identifier().IsMatch(exhibit.Language) || string.IsNullOrWhiteSpace(exhibit.Source) || exhibit.Source.Length > 20_000))
                Error(q.Id, "A code exhibit needs source of at most 20,000 characters and a lowercase language ID.");
            if (q.Kind == QuestionKind.CrossCheck) ValidateCrossCheck(p, q, objectiveIds, Error);
            else if (q.CrossCheck is not null) Error(q.Id, "Only cross-check questions carry a cross-check.");
            if (q.Kind != QuestionKind.CaseLab && q.Lab is not null) Error(q.Id, "Only case lab questions carry a lab.");
            if (q.Kind != QuestionKind.Writing && q.Writing is not null) Error(q.Id, "Only writing questions carry a writing task.");
            if (q.Kind != QuestionKind.Numeric && q.Grading.Tolerance is not null) Error(q.Id, "Only numeric questions have a tolerance.");
            if (q.KnowledgeLevel is { } level && !Enum.IsDefined(level)) Error(q.Id, "Invalid knowledgeLevel.");
            if (q.Kind != QuestionKind.ShortAnswer && q.Grading.IgnoreDiacritics is not null) Error(q.Id, "Only short-answer questions can ignore diacritics.");
        }
        foreach (var source in p.Sources)
            if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https") Error("sources", "Reference URLs must use HTTPS.");
        foreach (var b in p.Blueprints)
        {
            References(b.Id, b.ObjectiveIds);
            if (b.Size is not (AssessmentSize.Short or AssessmentSize.Full) || b.Count < 1 || b.Count > 100 || b.Minutes is < 1 or > 600) Error(b.Id, "Invalid size/count/duration.");
            if (b.ObjectiveWeights is { } weights && (!weights.Keys.ToHashSet().SetEquals(b.ObjectiveIds) || weights.Values.Any(w => w is <= 0 or > 1000)))
                Error(b.Id, "objectiveWeights needs one positive weight (at most 1000) for each blueprint objective.");
            if (b.RequiredKinds.Contains(QuestionKind.CrossCheck) || p.Questions.Any(q => q.Kind == QuestionKind.CrossCheck && b.QuestionIds?.Contains(q.Id) == true))
                Error(b.Id, "Blueprints cannot include cross-checks; learners open them from their interchange.");
            if (b.PassPoints is { } pass)
            {
                if (b.QuestionIds is null) Error(b.Id, "passPoints requires a fixed paper with a known possible score.");
                else
                {
                    var possible = p.Questions.Where(q => b.QuestionIds.Contains(q.Id)).Sum(q => q.Weight);
                    if (pass <= 0 || pass > possible) Error(b.Id, "passPoints must be positive and no greater than the paper's possible points.");
                }
            }
            if (errors.Count == 0)
                try { ExamComposer.Compose(p, b, [], "validation"); }
                catch (InvalidOperationException ex) { Error(b.Id, ex.Message); }
        }
        if (questionsEnabled && !sessionless && p.Blueprints.Length == 0) Error("blueprints", "Practice or assessments require at least one session blueprint.");
        var r = p.Readiness ?? new();
        if (r.ShortAttempts is < 0 or > 20 || r.FullAttempts is < 1 or > 20 || r.Threshold is < 0 or >= 100 || r.LookbackDays is < 1 or > 365 || r.MinimumFreshPercent is < 0 or > 100) Error("readiness", "Readiness policy is out of bounds.");
        if (r.ShortAttempts == 0 && !p.Blueprints.Any(b => b.Size == AssessmentSize.Full)) Error("readiness", "A readiness policy with shortAttempts 0 needs a full blueprint.");
        if (!Enum.IsDefined(p.Goal)) Error("goal", "Goal must be readiness, mastery, completion or review.");
        var m = p.Mastery ?? new();
        if (m.MinimumEvidence < 1 || m.Window < m.MinimumEvidence || m.Window > 20 || m.ProficientPercent is < 50 or > 100 || m.ReviewAfterDays is < 1 or > 365)
            Error("mastery", "Mastery policy is out of bounds: 1 ≤ minimumEvidence ≤ window ≤ 20, proficientPercent 50–100, reviewAfterDays 1–365.");
        else if (p.Goal == CourseGoal.Mastery)
        {
            var predictions = p.Predictions();
            // Like blueprint feasibility: an objective with too few families could never become proficient.
            // A cross-check finishes its objective by itself.
            foreach (var objective in p.Objectives.Where(o => !planned.Contains(o.Id) && !crossCheckObjectives.Contains(o.Id)))
                if (p.Questions.Where(q => q.ObjectiveIds.Contains(objective.Id) && !predictions.Contains(q.Id)).Select(q => q.FamilyId).Distinct().Count() < m.MinimumEvidence)
                    Error(objective.Id, $"A mastery goal needs at least {m.MinimumEvidence} question families for this objective.");
        }
        return errors.ToArray();
    }
}
