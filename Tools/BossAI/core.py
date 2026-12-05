"""Khan AI Core — loopback advisory service for Forgotten Khan NPCs."""

import json
import math
import os
import sys
import time
import threading
from collections import deque
import urllib.request
import urllib.error
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

MOVES = ("Pulse", "Melee", "Tiles", "Scan")
BACKEND = os.environ.get("KHAN_BACKEND", "ollama").lower()
MODEL = os.environ.get("KHAN_MODEL", "gemini-decision-1" if BACKEND == "gemini" else "qwen3:8b")
MODEL_ENABLED = os.environ.get("KHAN_MODEL_ENABLED", "1") == "1"
MODEL_URL = "http://127.0.0.1:11434/api/chat"
GEMINI_URL = "https://generativelanguage.googleapis.com/v1beta/decisions"
MODEL_TIMEOUT = float(os.environ.get("KHAN_MODEL_TIMEOUT", "1.5"))
HOST, PORT = "127.0.0.1", int(os.environ.get("KHAN_PORT", "8765"))
MAX_BODY = 4096
GEMINI_RPM = min(200, max(1, int(os.environ.get("KHAN_GEMINI_RPM_LIMIT", "30"))))
GEMINI_SESSION_LIMIT = min(10000, max(1, int(os.environ.get("KHAN_GEMINI_SESSION_LIMIT", "1000"))))
_gemini_lock = threading.Lock()
_gemini_calls = deque()
_gemini_total = 0
_warm_lock = threading.Lock()

MOVE_DESCRIPTIONS = {
    "Pulse": "Visible magic projectile that the player can reflect; supports the shield puzzle.",
    "Melee": "Authored close-range game animation with a visible warning and dodge window.",
    "Tiles": "Visible floor pattern that encourages the player to move out of marked tiles.",
    "Scan": "Visible cone-shaped game effect with a warning and dodge window.",
}


def consume_gemini_budget():
    """Cap requests locally; do not retry or switch billing tiers on failure."""
    global _gemini_total
    now = time.monotonic()
    with _gemini_lock:
        while _gemini_calls and now - _gemini_calls[0] >= 60:
            _gemini_calls.popleft()
        if len(_gemini_calls) >= GEMINI_RPM or _gemini_total >= GEMINI_SESSION_LIMIT:
            return False
        _gemini_calls.append(now)
        _gemini_total += 1
        return True


def gemini_decision(observation, choices):
    """Send only bounded, non-identifying fictional game state to Google."""
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not key:
        return None, "missing_key"
    if not consume_gemini_budget():
        return None, "local_budget"
    body = {
        "model": MODEL,
        "input": json.dumps({
            "game": "Forgotten Khan; fictional fantasy encounter",
            "state": observation,
        }, separators=(",", ":")),
        "questions": {
            "next_move": {
                "type": "choice",
                "instructions": (
                    "Choose the most fitting authored move for a fun, readable and varied "
                    "fictional game encounter. Use the state to consider the player's "
                    "observed play style, distance and previous move. Preserve puzzle "
                    "progress and dodge/reflect opportunities. Pick one option only."
                ),
                "criteria": {m: MOVE_DESCRIPTIONS[m] for m in choices},
            }
        },
    }
    try:
        req = urllib.request.Request(GEMINI_URL, json.dumps(body).encode(),
                                     {"Content-Type": "application/json"})
        # Never forward a credential to a different URL during a redirect.
        req.add_unredirected_header("x-goog-api-key", key)
        with urllib.request.urlopen(req, timeout=MODEL_TIMEOUT) as r:
            response = json.loads(r.read(65536))
        answer = response["answers"]["next_move"]
        move = answer["choice"]
        if answer.get("type") == "choice" and move in choices:
            return move, "ok"
        return None, "invalid_choice"
    except urllib.error.HTTPError as e:
        return None, "http_" + str(e.code)
    except (OSError, ValueError, KeyError, TypeError):
        return None, "unavailable"


def sanitize(data):
    if not isinstance(data, dict):
        raise ValueError("expected object")
    def number(key, low, high):
        value = data.get(key)
        if type(value) not in (int, float) or not math.isfinite(value):
            raise ValueError(key)
        return max(low, min(high, value))
    def flag(key):
        if type(data.get(key)) is not bool:
            raise ValueError(key)
        return data[key]
    return {
        **{k: int(number(k, 0, 10000)) for k in
           ("cycle", "samples", "attempts", "reflections", "dashes")},
        "phase": int(number("phase", 1, 2)),
        "distance": number("distance", 0, 30),
        **{k: number(k, 0, 1) for k in ("near", "shield", "movement")},
        **{k: flag(k) for k in ("coreOpen", "pulseDue", "meleeAllowed")},
        "previous": data.get("previous") if data.get("previous") in MOVES else "",
    }


def allowed(o):
    if o["pulseDue"]:
        return ["Pulse"]
    return [m for m in MOVES if (m != "Melee" or o["meleeAllowed"]) and m != o["previous"]]


def fallback(o):
    scores = {
        "Pulse": .95 + min(1, o["distance"] / 8) * .25 -
                 o["shield"] * .45 - min(3, o["reflections"]) * .12,
        "Melee": .8 + o["near"] * .55,
        "Tiles": .75 + (1 - o["movement"]) * .45 + o["shield"] * .25,
        "Scan": .72 + o["movement"] * .52 + min(4, o["dashes"]) * .04,
    }
    return max(allowed(o), key=scores.__getitem__)


def choose(data, model_enabled=MODEL_ENABLED):
    o = sanitize(data)
    choices = allowed(o)
    if model_enabled and len(choices) > 1:
        if BACKEND == "gemini":
            move, status = gemini_decision(o, choices)
            if move in choices:
                print(f"Gemini decision: {move}", flush=True)
                return {"move": move, "source": "model", "provider": "gemini"}
            print(f"Gemini fallback: {status}", flush=True)
            return {"move": fallback(o), "source": "rules"}
        if BACKEND != "ollama":
            return {"move": fallback(o), "source": "rules"}
        prompt = (
            "You are the fictional Matrix Keeper game NPC. Choose one of "
            "the allowed, authored game moves for this turn. Pulse is a reflectable "
            "magic projectile and required for puzzle progress. Melee is a close-range "
            "game animation. Tiles paints a visible floor pattern. Scan paints a "
            "visible cone. Prefer variety, fair telegraphs and a fun fight. "
            "Never invent new moves. Return only a JSON object with move."
        )
        body = {
            "model": MODEL, "stream": False, "think": False, "keep_alive": "30m",
            "format": {"type": "object", "properties": {
                "move": {"type": "string", "enum": choices}},
                "required": ["move"], "additionalProperties": False},
            "options": {"temperature": 0.25, "num_predict": 40, "num_ctx": 2048},
            "messages": [{"role": "system", "content": prompt},
                         {"role": "user", "content": json.dumps(o)}],
        }
        try:
            req = urllib.request.Request(MODEL_URL, json.dumps(body).encode(),
                                         {"Content-Type": "application/json"})
            with urllib.request.urlopen(req, timeout=MODEL_TIMEOUT) as r:
                response = json.loads(r.read(65536))
            move = json.loads(response["message"]["content"])["move"]
            if move in choices:
                return {"move": move, "source": "model"}
        except (OSError, ValueError, KeyError, TypeError):
            pass
    return {"move": fallback(o), "source": "rules"}


def dragon_choose(data, model_enabled=MODEL_ENABLED):
    if not isinstance(data, dict) or data.get("phase") not in ("air", "ground"):
        raise ValueError("phase")
    def numeric(key, low, high):
        value = data.get(key)
        if type(value) not in (int, float) or not math.isfinite(value):
            raise ValueError(key)
        return max(low, min(high, value))
    o = {"phase": data["phase"], "distance": numeric("distance", 0, 30),
         **{k: numeric(k, 0, 1) for k in ("shield", "near", "mobility", "dash", "reflection")},
         "sidestep": numeric("sidestep", -1, 1), "samples": numeric("samples", 0, 10000)}
    if o["phase"] == "air":
        choices = ["VolleyFast", "VolleyNormal", "VolleySlow"]
        local = "VolleySlow" if o["shield"] > .55 else "VolleyFast" if o["mobility"] > .55 else "VolleyNormal"
    else:
        choices = ["Bite", "Sweep"]
        local = "Sweep" if o["shield"] > .55 or o["dash"] > .24 or o["near"] < .22 else "Bite"
    if model_enabled and BACKEND == "ollama":
        body = {"model": MODEL, "stream": False, "think": False, "keep_alive": "30m",
                "format": {"type": "object", "properties": {"move": {"type": "string", "enum": choices}},
                           "required": ["move"], "additionalProperties": False},
                "options": {"temperature": .25, "num_predict": 40, "num_ctx": 2048},
                "messages": [{"role": "system", "content": "Choose an authored move for a fair fictional dragon battle. Air: change the timing of three reflectable fireballs, never remove them. Ground: Bite or telegraphed Sweep. Consider player habits, preserve reaction windows. Return only JSON move."},
                             {"role": "user", "content": json.dumps(o)}]}
        try:
            req = urllib.request.Request(MODEL_URL, json.dumps(body).encode(), {"Content-Type": "application/json"})
            with urllib.request.urlopen(req, timeout=MODEL_TIMEOUT) as response:
                move = json.loads(json.loads(response.read(65536))["message"]["content"])["move"]
            if move in choices:
                print(f"Dragon GPU decision: {move}", flush=True)
                return {"move": move, "source": "model"}
        except (OSError, ValueError, KeyError, TypeError):
            pass
    return {"move": local, "source": "rules"}


HINTS = {
    "shield": ("Бей даже через щит. Отрази один импульс ПКМ, чтобы открыть ядро на 14 секунд.",
               "Щит снижает урон вдвое. Верни импульс Хранителю и атакуй открытое ядро."),
    "pulse": ("Импульс приближается. Повернись к нему и подними щит.",
              "Верни снаряд Хранителю: держи щит лицом к импульсу."),
    "open": ("Защита снята. Сейчас можно наносить урон ядру.",
             "Ядро уязвимо. Используй открывшееся окно для атаки."),
    "tiles": ("Красные плиты опасны. Немедленно покинь отмеченную область.",
              "Система переписывает пол. Переместись на безопасные плиты."),
    "scan": ("Волна сканирования. Уклоняйся в сторону из конуса.",
             "Выйди из сектора сканирования рывком Q."),
    "melee": ("Хранитель замахнулся. Увеличь дистанцию.",
              "Не стой перед ним во время замаха — отойди."),
    "time": ("Таймстоп заряжается. Пока можешь двигаться, отойди подальше.",
             "Скоро время остановится. Создай дистанцию сейчас."),
    "frozen": ("Время остановлено. Дождись восстановления движения.",
               "Связь сохранена. После восстановления времени снова двигайся."),
    "dimension": ("Соедини три блока с разъёмами того же цвета. Удерживай E.",
                  "Наведи прицел на блок, удерживай E и перенеси его к цветному разъёму."),
    "won": ("Матрица отключена. Дождись дешифровки способности и пройди в портал.",
            "Хранитель повержен. Дешифрую его способность; затем выход через портал."),
}


def hint(data, model_enabled=MODEL_ENABLED):
    if not isinstance(data, dict) or data.get("context") not in HINTS:
        raise ValueError("context")
    context = data["context"]
    lines = HINTS[context]
    result = {"text": lines[0], "source": "rules", "context": context}
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not model_enabled or BACKEND != "gemini" or not key or not consume_gemini_budget():
        return result
    body = {
        "model": MODEL,
        "input": json.dumps({"game": "Forgotten Khan fictional fantasy game",
                             "context": context,
                             "phase": 2 if data.get("phase") == 2 else 1,
                             "shieldHeld": data.get("shieldHeld") is True}),
        "questions": {"hint": {"type": "choice",
            "instructions": "Choose the more helpful Russian subtitle for the fictional Architect guide now. Only select an approved line.",
            "criteria": {"a": lines[0], "b": lines[1]}}},
    }
    try:
        req = urllib.request.Request(GEMINI_URL, json.dumps(body).encode(),
                                     {"Content-Type": "application/json"})
        req.add_unredirected_header("x-goog-api-key", key)
        with urllib.request.urlopen(req, timeout=MODEL_TIMEOUT) as r:
            answer = json.loads(r.read(65536))["answers"]["hint"]
        if answer.get("type") == "choice" and answer.get("choice") in ("a", "b"):
            result.update(text=lines[answer["choice"] == "b"], source="model")
            print(f"Gemini Architect hint: {context}", flush=True)
    except (OSError, ValueError, KeyError, TypeError):
        pass
    return result


def model_ready():
    if not MODEL_ENABLED:
        return False
    if BACKEND == "gemini":
        return bool(os.environ.get("GEMINI_API_KEY", "").strip())
    try:
        with urllib.request.urlopen("http://127.0.0.1:11434/api/tags", timeout=.5) as r:
            tags = json.loads(r.read(65536))
        return any(entry.get("name") == MODEL for entry in tags.get("models", []))
    except (OSError, ValueError, TypeError):
        return False


def warm_model():
    if not MODEL_ENABLED or BACKEND != "ollama" or not _warm_lock.acquire(blocking=False):
        return
    try:
        body = {"model": MODEL, "prompt": "", "stream": False, "keep_alive": "30m", "options": {"num_ctx": 2048}}
        req = urllib.request.Request("http://127.0.0.1:11434/api/generate", json.dumps(body).encode(), {"Content-Type":"application/json"})
        with urllib.request.urlopen(req, timeout=90) as response:
            response.read(65536)
    except (OSError, ValueError):
        pass
    finally:
        _warm_lock.release()


class Handler(BaseHTTPRequestHandler):
    def send_json(self, status, payload):
        body = json.dumps(payload).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        try:
            self.wfile.write(body)
        except (BrokenPipeError, ConnectionResetError):
            pass

    def do_GET(self):
        if self.path != "/health":
            self.send_json(404, {"error": "not found"})
        else:
            ready = model_ready()
            self.send_json(200, {"status": "ok", "model": MODEL,
                                 "backend": BACKEND,
                                 "model_enabled": MODEL_ENABLED,
                                 "model_configured": ready,
                                 "model_installed": ready if BACKEND == "ollama" else False})

    def do_POST(self):
        if self.path == "/warm":
            threading.Thread(target=warm_model, daemon=True).start()
            return self.send_json(200, {"status": "warming"})
        if self.path not in ("/decide", "/hint", "/dragon"):
            return self.send_json(404, {"error": "not found"})
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if not 0 < length <= MAX_BODY:
                return self.send_json(413, {"error": "invalid body size"})
            payload = json.loads(self.rfile.read(length))
            result = hint(payload) if self.path == "/hint" else dragon_choose(payload) if self.path == "/dragon" else choose(payload)
        except (ValueError, TypeError, OverflowError):
            return self.send_json(400, {"error": "invalid observation"})
        self.send_json(200, result)


if __name__ == "__main__":
    if "--probe" in sys.argv:
        if BACKEND != "gemini":
            print("Probe requires KHAN_BACKEND=gemini.")
            raise SystemExit(2)
        sample = sanitize(dict(phase=1, cycle=2, samples=20, attempts=0,
                               reflections=0, dashes=2, distance=7, near=0,
                               shield=.3, movement=.7, coreOpen=False,
                               pulseDue=False, meleeAllowed=False, previous=""))
        move, status = gemini_decision(sample, allowed(sample))
        print(f"Gemini API: {status}" + (f"; move={move}" if move else ""), flush=True)
        raise SystemExit(0 if move else 1)
    print(f"Khan AI Core listening on {HOST}:{PORT}; backend={BACKEND}; model={MODEL}", flush=True)
    ThreadingHTTPServer((HOST, PORT), Handler).serve_forever()
