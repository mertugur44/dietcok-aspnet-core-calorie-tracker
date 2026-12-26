"""Run against a disposable DietCok instance with the default food seed.

Start the app with either provider, then run:
python tests/decimal_separator.py http://localhost:5000
"""
import json
import re
import sys
import unittest
import uuid
from urllib.parse import urlencode
from urllib.request import HTTPCookieProcessor, build_opener


class DecimalSeparatorTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.client = build_opener(HTTPCookieProcessor())
        credentials = {"Username": "test_" + uuid.uuid4().hex, "Password": uuid.uuid4().hex}
        cls.request("/Account/Register", dict(credentials, DailyCalorieGoal=2000))
        cls.request("/Account/Login", credentials)
        foods = json.loads(cls.request("/api/FoodApi"))
        cls.banana = next(food["id"] for food in foods if food["name"] == "Muz (100g)")

    @classmethod
    def request(cls, path, fields=None):
        data = urlencode(fields).encode() if fields else None
        with cls.client.open(cls.url + path, data, timeout=15) as response:
            return response.read().decode()

    def check_quantity(self, quantity, date):
        self.request("/consumption/add", {
            "date": date, "foodId": self.banana, "mealType": "BREAKFAST", "amount": quantity
        })
        # A separate GET reads the persisted value from the configured database.
        daily = self.request("/day/" + date)
        self.assertRegex(daily, r"<td>1[.,]1 x 100g</td>")
        self.assertIn('class="summary-stat-big">97<', daily)
        self.assertRegex(daily, r'class="meal-total">\s*98 kcal')
        self.assertEqual(re.findall(r'class="macro-val">([^<]+)', daily), ["1.2", "25.1", "0.3"])

        month = self.request("/dashboard?year=2025&month=3")
        day = month.split(f'href="/day/{date}"', 1)[1].split("</a>", 1)[0]
        for value in ("97 kcal", "Pro: 1g", "Kar: 25g", "Yağ: 0g"):
            self.assertIn(value, day)

    def test_decimal_point(self):
        self.check_quantity("1.1", "2025-03-15")

    def test_decimal_comma(self):
        self.check_quantity("1,1", "2025-03-16")


if __name__ == "__main__":
    DecimalSeparatorTests.url = sys.argv.pop(1).rstrip("/")
    unittest.main()
