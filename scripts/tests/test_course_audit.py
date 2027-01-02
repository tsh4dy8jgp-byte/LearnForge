"""Run python3 -m unittest discover -s scripts/tests -p 'test_course_audit.py'."""
import itertools
import sys
import unittest
from pathlib import Path
from statistics import mean

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from audit_course_questions import analyze, signals, summary, top_set


class AuditTests(unittest.TestCase):
    def test_tied_choices_match_uniform_random_order(self):
        for values in ([1, 2, 3, 4], [2, 1, 2, 2], [3, 3, 3, 3]):
            for size in (1, 2, 3):
                for keys in itertools.combinations(range(4), size):
                    def wins(order):
                        picked = sorted(order, key=values.__getitem__, reverse=True)[:size]
                        return set(picked) == set(keys)
                    expected = mean(wins(order) for order in itertools.permutations(range(4)))
                    self.assertAlmostEqual(top_set(values, set(keys)), expected)

    def test_option_order_and_leading_spaces_do_not_matter(self):
        choices = [dict(id=str(i), text=t) for i, t in enumerate(("slow", "steady", "short", " long  "))]
        for order in itertools.permutations(choices):
            result = signals("Find the steady observation", order, ["0"])
            self.assertEqual((result["chance"], result["longest"], result["shortest"]), (.25, 0, .5))
            self.assertNotIn("shortest", result["flags"])

    def test_predict_and_reserve_families_without_double_counting(self):
        def item(name, family):
            return dict(id=name, familyId=family, kind="numeric", objectiveIds=["o"],
                        prompt="Count", explanation="x", grading=dict(policy="exact", correct=["1"]))
        pack = dict(version="1", objectives=[dict(id="o")], reserveFixedPapers=True,
                    lessons=[dict(objectiveIds=["o"], blocks=[
                        dict(kind="question", questionId="inline"),
                        dict(kind="flow", flow=dict(cases=[dict(steps=[dict(questionId="predict")])]))])],
                    blueprints=[dict(id="exam", questionIds=["x"])],
                    questions=[item(i, f) for i, f in [("inline","a"),("predict","b"),("x","c"),
                                                       ("y","c"),("z","d"),("w","d")]])
        result = analyze(pack)
        self.assertEqual([r["area"] for r in result["questions"]],
                         ["lesson", "prediction", "reserved", "reserved", "pool", "pool"])
        self.assertEqual(result["stops"][0]["families"], 1)
        self.assertIsNone(summary(result["questions"])["chance"])
        pack["reserveFixedPapers"] = False
        self.assertEqual(analyze(pack)["stops"][0]["families"], 2)
