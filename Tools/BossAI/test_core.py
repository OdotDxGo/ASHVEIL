import unittest
import json
import os
import urllib.error
from unittest.mock import patch, MagicMock
from core import choose, sanitize, hint, HINTS, dragon_choose

def obs(**kwargs):
    result = dict(phase=1, cycle=1, samples=20, attempts=1, distance=7,
                  reflections=0, dashes=0, near=0., shield=0., movement=0.,
                  coreOpen=False, pulseDue=False, meleeAllowed=False)
    result.update(kwargs)
    return result

class CoreTest(unittest.TestCase):
    def test_dragon_model_and_fallback(self):
        state=dict(phase="air",distance=8,shield=.8,near=.1,mobility=.2,dash=0,reflection=.5,sidestep=0,samples=20)
        self.assertEqual(dragon_choose(state,False)["move"],"VolleySlow")
        response=MagicMock()
        response.__enter__.return_value.read.return_value=json.dumps({"message":{"content":"{\"move\":\"VolleyFast\"}"}}).encode()
        with patch("core.BACKEND","ollama"),patch("core.urllib.request.urlopen",return_value=response):
            self.assertEqual(dragon_choose(state,True),{"move":"VolleyFast","source":"model"})
            state["phase"]="ground"
            self.assertEqual(dragon_choose(state,True),{"move":"Sweep","source":"rules"})
    def test_architect_offline(self):
        for context, lines in HINTS.items():
            self.assertEqual(hint({"context": context}, False),
                             {"text": lines[0], "context": context, "source": "rules"})
        with self.assertRaises(ValueError):
            hint({"context":"unknown"}, False)

    def test_architect_gemini(self):
        response = MagicMock()
        response.__enter__.return_value.read.return_value = json.dumps(
            {"answers":{"hint":{"type":"choice","choice":"b"}}}).encode()
        with patch("core.BACKEND","gemini"), patch.dict(os.environ, {"GEMINI_API_KEY":"synthetic-test-key"}), \
             patch("core.consume_gemini_budget", return_value=True), \
             patch("core.urllib.request.urlopen", return_value=response):
            self.assertEqual(hint({"context":"open"}, True),
                             {"context":"open","source":"model","text":HINTS["open"][1]})

    def test_progress(self):
        result = choose(obs(pulseDue=True, shield=1., reflections=8), False)
        self.assertEqual(result["move"], "Pulse")

    def test_variety(self):
        self.assertEqual(choose(obs(distance=2, near=1., meleeAllowed=True), False)["move"], "Melee")
        self.assertEqual(choose(obs(shield=1., reflections=5), False)["move"], "Tiles")
        self.assertEqual(choose(obs(movement=1., dashes=6), False)["move"], "Scan")

    def test_untrusted_observation(self):
        with self.assertRaises(ValueError):
            sanitize(obs(shield="invalid"))

    def test_model_advice(self):
        response = MagicMock()
        response.__enter__.return_value.read.return_value = json.dumps(
            {"message": {"content": '{"move":"Scan"}'}}).encode()
        with patch("core.urllib.request.urlopen", return_value=response):
            self.assertEqual(choose(obs(), True), {"move": "Scan", "source": "model"})

    def test_model_cannot_override_constraints(self):
        response = MagicMock()
        response.__enter__.return_value.read.return_value = json.dumps(
            {"message": {"content": '{"move":"Melee"}'}}).encode()
        with patch("core.urllib.request.urlopen", return_value=response):
            self.assertEqual(choose(obs(), True)["source"], "rules")

    def test_gemini_advice_and_only_allowed_choices(self):
        response = MagicMock()
        response.__enter__.return_value.read.return_value = json.dumps(
            {"answers":{"next_move":{"type":"choice","choice":"Scan","confidence":.92}}}).encode()
        with patch("core.BACKEND","gemini"), patch("core.MODEL","gemini-decision-1"), \
             patch.dict(os.environ, {"GEMINI_API_KEY":"synthetic-test-key"}), \
             patch("core.consume_gemini_budget", return_value=True), \
             patch("core.urllib.request.urlopen", return_value=response) as request:
            result = choose(obs(previous="Pulse"), True)
            self.assertEqual(result, {"move":"Scan","source":"model","provider":"gemini"})
            req = request.call_args.args[0]
            self.assertEqual(req.full_url, "https://generativelanguage.googleapis.com/v1beta/decisions")
            self.assertIn("synthetic-test-key", req.unredirected_hdrs.values())
            payload = json.loads(req.data)
            self.assertEqual(set(payload["questions"]["next_move"]["criteria"]), {"Tiles","Scan"})
            self.assertNotIn("synthetic-test-key", req.data.decode())

    def test_gemini_error_retains_fallback(self):
        exc = urllib.error.HTTPError("https://example.invalid", 429, "test", {}, None)
        with patch("core.BACKEND","gemini"), patch.dict(os.environ, {"GEMINI_API_KEY":"synthetic-test-key"}), \
             patch("core.consume_gemini_budget", return_value=True), \
             patch("core.urllib.request.urlopen", side_effect=exc):
            self.assertEqual(choose(obs(), True)["source"], "rules")

    def test_gemini_forced_pulse_uses_no_api(self):
        with patch("core.BACKEND","gemini"), patch("core.gemini_decision") as decision:
            self.assertEqual(choose(obs(pulseDue=True), True)["move"], "Pulse")
            decision.assert_not_called()

if __name__ == "__main__":
    unittest.main()
