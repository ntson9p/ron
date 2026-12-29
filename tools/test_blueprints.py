"""Offline authoring checks. No game files are written."""
import math
import unittest
from dataclasses import replace
from random import Random

import tide
import quay
from blueprints import Catalog, PORTS


def model(plan):
    quay.groups.clear()
    quay.rng.seed(71)
    quay.group(plan.name, 14)
    supports = tide.shell_from_plan(plan)
    return quay.groups[0][2], supports


class BuildingTests(unittest.TestCase):
    def setUp(self):
        self.catalog = Catalog()

    def test_bad_plans(self):
        plan = self.catalog.patterns["guild"]
        for invalid in (dict(bays=4), dict(levels=[]), dict(levels=[-3]),
                        dict(width=float("nan")), dict(thickness=8), dict(cover="none"),
                        dict(roof="terrace"), dict(frame="glass"), dict(accent="00"),
                        dict(wall="paper"), dict(course=.1), dict(unit=.5)):
            with self.subTest(invalid=invalid), self.assertRaises(ValueError):
                replace(plan, **invalid)

    def test_deterministic_and_parametric(self):
        plan = self.catalog.patterns["bond"]
        first, supports = model(plan)
        self.assertEqual(first, model(plan)[0])
        self.assertNotEqual(first, model(replace(plan, levels=[21, 17, 18]))[0])
        self.assertNotEqual(first, model(replace(plan, thickness=3.2))[0])
        record = plan.describe("bond", (8, 11, 0, -.55), 35, len(first), supports)
        self.assertEqual(record["origin"], [8, 0, 11])
        self.assertEqual(record["angle"], -.55)
        self.assertEqual(record["levels"], [20, 17])

    def test_variants(self):
        count = 0
        rng = Random(117)
        for key, base in self.catalog.patterns.items():
            for i in range(24):
                plan = replace(base, width=rng.uniform(base.width, base.width+8),
                               depth=rng.uniform(base.depth, base.depth+8),
                               levels=[rng.uniform(16, 23) for _ in range(1+i%3)])
                faces, supports = model(plan)
                self.assertGreater(len(faces), 100)
                points = [point for _, vertices in faces for point in vertices]
                self.assertTrue(all(math.isfinite(v) for pt in points for v in pt))
                self.assertGreaterEqual(max(p[2] for p in points), plan.eaves + plan.rise - .01)
                for start,end,x,z,y,r in supports:
                    self.assertTrue(0 <= start < end <= len(faces))
                    self.assertTrue(r > 0 and y >= plan.eaves)
                count += 1
        print(f"Built and checked {count} individual exterior variants")

    def test_catalog_coverage(self):
        used = set()
        for age, port in enumerate(PORTS):
            for section in ("inland", "wharf"):
                used.update(key for key, *_ in self.catalog.plots(age, section))
        self.assertEqual(used, set(self.catalog.patterns)|set(self.catalog.assemblies))

    def test_compounds(self):
        for key,parts in self.catalog.assemblies.items():
            for plan,x,z,angle in parts:
                self.assertTrue(model(plan)[0])
        p=self.catalog.patterns["guild"]
        for offset in (0,30,155):
            with self.assertRaises(ValueError):
                Catalog._validate("bad",[(p,0,0,0),(p,offset,0,0)])
        Catalog._validate("bent",[(p,0,0,0),(p,50,0,90)])


if __name__ == "__main__":
    unittest.main()
