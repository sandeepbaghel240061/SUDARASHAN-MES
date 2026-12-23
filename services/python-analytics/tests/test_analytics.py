import json
import os
import sys
import threading
import unittest
import urllib.error
import urllib.request
from http.server import ThreadingHTTPServer

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))

import analytics  # noqa: E402
import app  # noqa: E402


class ForecastTests(unittest.TestCase):
    def test_straight_line_is_continued(self):
        result = analytics.forecast([float(day) for day in range(1, 21)], 3)
        self.assertEqual(result["method"], "holt-linear")
        for step, value in enumerate(result["forecast"], start=1):
            self.assertAlmostEqual(value, 20 + step, delta=0.01)
        self.assertEqual(len(result["lower"]), 3)
        self.assertLessEqual(result["lower"][0], result["forecast"][0])
        self.assertGreaterEqual(result["upper"][0], result["forecast"][0])

    def test_weekly_pattern_is_found_with_a_season(self):
        pattern = [10, 12, 11, 13, 12, 3, 2]
        values = [float(pattern[day % 7]) for day in range(28)]
        result = analytics.forecast(values, 7, 7)
        self.assertTrue(result["method"].startswith("holt-winters"))
        for step in range(7):
            self.assertAlmostEqual(result["forecast"][step], pattern[step], delta=0.5)

    def test_season_is_ignored_when_the_series_is_too_short(self):
        result = analytics.forecast([1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0], 2, 7)
        self.assertEqual(result["method"], "holt-linear")

    def test_bad_input_is_refused(self):
        with self.assertRaises(analytics.InputError):
            analytics.forecast([1.0, 2.0], 3)
        with self.assertRaises(analytics.InputError):
            analytics.forecast([1.0, 2.0, "x"], 3)
        with self.assertRaises(analytics.InputError):
            analytics.forecast([1.0, 2.0, 3.0], 0)
        with self.assertRaises(analytics.InputError):
            analytics.forecast([1.0, 2.0, float("nan")], 2)


class AnomalyTests(unittest.TestCase):
    def test_outlier_is_found(self):
        result = analytics.anomalies([10, 11, 10, 12, 11, 10, 95, 11, 10])
        self.assertEqual(result["indexes"], [6])
        self.assertGreater(result["scores"][6], 3.5)

    def test_flat_series_with_one_different_value(self):
        result = analytics.anomalies([5, 5, 5, 5, 6, 5, 5])
        self.assertEqual(result["indexes"], [4])
        self.assertEqual(result["scores"][4], 999.0)

    def test_threshold_must_be_positive(self):
        with self.assertRaises(analytics.InputError):
            analytics.anomalies([1, 2, 3], 0)


class HttpTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = ThreadingHTTPServer(("127.0.0.1", 0), app.create_handler("secret"))
        cls.port = cls.server.server_address[1]
        threading.Thread(target=cls.server.serve_forever, daemon=True).start()

    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown()

    def _post(self, path, body, key="secret"):
        request = urllib.request.Request(
            f"http://127.0.0.1:{self.port}{path}",
            data=json.dumps(body).encode(),
            headers={"Content-Type": "application/json", **({"X-Api-Key": key} if key else {})},
        )
        try:
            with urllib.request.urlopen(request) as response:
                return response.status, json.loads(response.read())
        except urllib.error.HTTPError as error:
            return error.code, json.loads(error.read())

    def test_health_needs_no_key(self):
        with urllib.request.urlopen(f"http://127.0.0.1:{self.port}/health") as response:
            self.assertEqual(json.loads(response.read())["status"], "ok")

    def test_calls_without_the_key_are_refused(self):
        status, _ = self._post("/v1/forecast", {"values": [1, 2, 3, 4], "horizon": 2}, key=None)
        self.assertEqual(status, 401)
        status, _ = self._post("/v1/forecast", {"values": [1, 2, 3, 4], "horizon": 2}, key="wrong")
        self.assertEqual(status, 401)

    def test_forecast_and_anomalies(self):
        status, body = self._post("/v1/forecast", {"values": [1, 2, 3, 4, 5], "horizon": 2})
        self.assertEqual(status, 200)
        self.assertEqual(len(body["forecast"]), 2)
        status, body = self._post("/v1/anomalies", {"values": [1, 1, 1, 1, 50], "threshold": 3.5})
        self.assertEqual(status, 200)
        self.assertEqual(body["indexes"], [4])

    def test_bad_input_gives_400(self):
        status, body = self._post("/v1/forecast", {"values": "no", "horizon": 2})
        self.assertEqual(status, 400)
        self.assertIn("error", body)


if __name__ == "__main__":
    unittest.main()
