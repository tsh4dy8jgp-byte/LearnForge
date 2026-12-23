import unittest

import models as m
import recipes as r
from sqlalchemy import create_engine, event, func, select
from sqlalchemy.exc import IntegrityError
from sqlalchemy.orm import Session


class SqlAlchemy(unittest.TestCase):
    def setUp(self):
        self.engine = create_engine("sqlite://")
        event.listen(self.engine, "connect", lambda connection, _: connection.execute("PRAGMA foreign_keys = ON"))
        m.Base.metadata.create_all(self.engine)
        self.session = Session(self.engine)
        self.addCleanup(self.engine.dispose)
        self.addCleanup(self.session.close)
        self.queries = []
        event.listen(self.engine, "before_cursor_execute", lambda *args: self.queries.append(args[2]))

    def fill(self):
        s = self.session
        self.soup = r.add_recipe(s, "Potato soup", 40, [("potato", 500, "g"), ("onion", 1, "pc")], ["Soup", "cheap"])
        self.salad = r.add_recipe(s, "Potato salad", 25, [("potato", 800, "g"), ("oil", 30, "ml")], ["cheap", "cold"])
        self.cake = r.add_recipe(s, "Cake 100%", 70, [("sugar", 200, "g"), ("oil", 2, "tbsp")], ["sweet"])
        s.commit()

    def count(self, what):
        return self.session.scalar(select(func.count()).select_from(what))

    def test_models(self):
        """1. The models save and load"""
        recipe = m.Recipe(title="Tea", minutes=5, ingredients=[m.Ingredient(name="water", amount=200, unit="ml")], tags=[m.Tag(name="hot")])
        self.session.add(recipe)
        self.session.commit()
        self.session.expunge_all()
        loaded = self.session.scalars(select(m.Recipe)).one()
        self.assertEqual((loaded.title, loaded.ingredients[0].name, loaded.tags[0].name, loaded.ingredients[0].recipe.title), ("Tea", "water", "hot", "Tea"))

    def test_rules(self):
        """2. The database refuses broken data"""
        self.fill()
        for build in (lambda: m.Recipe(title="Potato soup", minutes=5), lambda: m.Recipe(title="X", minutes=0), lambda: m.Recipe(title=None, minutes=5),
                      lambda: m.Recipe(title="Y", minutes=1, ingredients=[m.Ingredient(name="a", amount=1, unit="g"), m.Ingredient(name="a", amount=2, unit="g")])):
            with self.assertRaises(IntegrityError):
                self.session.add(build())
                self.session.flush()
            self.session.rollback()

    def test_add(self):
        """3. add_recipe: uses existing tags again"""
        self.fill()
        self.assertEqual((self.count(m.Tag), self.count(m.recipe_tag)), (4, 5))
        tea = r.add_recipe(self.session, "Tea", 5, [], ["HOT", " hot ", "cheap", ""])
        self.assertEqual(([tag.name for tag in tea.tags], self.count(m.Tag)), (["hot", "cheap"], 5))
        self.assertIsNotNone(tea.id)

    def test_find(self):
        """4. find: filters alone and together"""
        self.fill()
        def titles(**filters):
            return [recipe.title for recipe in r.find(self.session, **filters)]
        self.assertEqual(titles(), ["Cake 100%", "Potato salad", "Potato soup"])
        self.assertEqual((titles(text="POTATO"), titles(text="0%"), titles(text="_")), (["Potato salad", "Potato soup"], ["Cake 100%"], []))
        self.assertEqual((titles(tag="Cheap", minutes=30), titles(minutes=0), titles(tag="x")), (["Potato salad"], [], []))

    def test_overview(self):
        """5. overview: at most three queries"""
        self.fill()
        for n in range(10):
            r.add_recipe(self.session, f"R{n}", 5, [("a", 1, "g")], ["x"])
        self.session.commit()
        self.session.expunge_all()
        self.queries.clear()
        rows = r.overview(self.session)
        self.assertEqual(rows[:2], [("Cake 100%", 2, ["sweet"]), ("Potato salad", 2, ["cheap", "cold"])])
        self.assertEqual(len(rows), 13)
        self.assertLessEqual(len(self.queries), 3)

    def test_rename(self):
        """6. rename_tag: renames or merges"""
        self.fill()
        r.rename_tag(self.session, "sweet", "dessert")
        r.rename_tag(self.session, "cold", "cheap")
        r.rename_tag(self.session, "cheap", "cheap")
        self.session.commit()
        self.session.expunge_all()
        self.assertEqual({t: tags for t, _, tags in r.overview(self.session)}, {"Cake 100%": ["dessert"], "Potato salad": ["cheap"], "Potato soup": ["cheap", "soup"]})
        self.assertEqual(self.count(m.Tag), 3)
        with self.assertRaises(LookupError):
            r.rename_tag(self.session, "nothing", "x")

    def test_shopping(self):
        """7. shopping_list: added up in one query"""
        self.fill()
        ids = [self.soup.id, self.salad.id, self.cake.id]
        self.queries.clear()
        self.assertEqual(r.shopping_list(self.session, ids), [("oil", 30, "ml"), ("oil", 2, "tbsp"), ("onion", 1, "pc"), ("potato", 1300, "g"), ("sugar", 200, "g")])
        self.assertLessEqual(len(self.queries), 1)

    def test_slow_down(self):
        """7. slow_down: one command for all rows"""
        self.fill()
        self.queries.clear()
        self.assertEqual(r.slow_down(self.session, "cheap", 10), 2)
        self.assertEqual(len(self.queries), 1)
        self.session.expire_all()
        self.assertEqual({recipe.title: recipe.minutes for recipe in r.find(self.session)}, {"Cake 100%": 70, "Potato salad": 27, "Potato soup": 44})

    def test_delete(self):
        """8. delete_recipe: ingredients disappear, tags stay"""
        self.fill()
        self.assertTrue(r.delete_recipe(self.session, self.soup.id))
        self.session.commit()
        self.assertEqual([self.count(what) for what in (m.Recipe, m.Ingredient, m.Tag, m.recipe_tag)], [2, 4, 4, 3])
        self.assertFalse(r.delete_recipe(self.session, 999))
