"""Session size cap for Claude Code sessions in this project.

Run as a hook with one argument:
  post  PostToolUse: at or above SOFT_CAP, tell the session to wrap up.
  pre   PreToolUse: at or above HARD_CAP, block every tool except Write and git in Bash.

Context size comes from the last assistant usage entry in the session transcript.
Any error lets the tool call through: the cap must never break a session.
"""

import json
import sys

SOFT_CAP = 150_000
HARD_CAP = 200_000
TAIL_SIZES = (300_000, 4_000_000)  # bytes read from the end of the transcript, smallest first

SOFT_MESSAGE = ("Context is at {k}K tokens. Don't start a new step. If the step you're on can be finished and "
                "checked in about 15 calls, finish and commit it; otherwise commit what passes or write a short "
                "hand-over note (about a page: done, left, files and lines). Then report and stop.")
HARD_MESSAGE = ("Context cap reached ({k}K tokens). Commit or write a hand-over note, report and end "
                "your turn; the user will start a fresh session. Only Write and git commands in the Bash "
                "tool still run.")


def read_tail(path, size):
    with open(path, "rb") as f:
        f.seek(0, 2)
        end = f.tell()
        f.seek(max(0, end - size))
        data = f.read()
    lines = data.decode("utf-8", errors="replace").splitlines()
    return lines if end <= size else lines[1:]  # the first line may be cut


def context_tokens(transcript_path):
    for size in TAIL_SIZES:
        for line in reversed(read_tail(transcript_path, size)):
            if '"usage"' not in line:
                continue
            try:
                entry = json.loads(line)
            except ValueError:
                continue
            message = entry.get("message")
            if entry.get("type") != "assistant" or entry.get("isSidechain") or not isinstance(message, dict):
                continue
            usage = message.get("usage")
            if isinstance(usage, dict):
                return (usage.get("input_tokens", 0) + usage.get("cache_read_input_tokens", 0)
                        + usage.get("cache_creation_input_tokens", 0))
    return 0


def is_allowed_at_hard_cap(tool_name, tool_input):
    if tool_name == "Write":
        return True
    if tool_name == "Bash":
        command = str(tool_input.get("command", "")).lstrip()
        return command == "git" or command.startswith("git ")
    return False


def main():
    mode = sys.argv[1] if len(sys.argv) > 1 else ""
    hook = json.load(sys.stdin)
    tokens = context_tokens(hook["transcript_path"])
    k = tokens // 1000

    if mode == "pre" and tokens >= HARD_CAP:
        if not is_allowed_at_hard_cap(hook.get("tool_name", ""), hook.get("tool_input") or {}):
            sys.stderr.write(HARD_MESSAGE.format(k=k))
            return 2
    elif mode == "post" and tokens >= SOFT_CAP:
        print(json.dumps({"hookSpecificOutput": {
            "hookEventName": "PostToolUse",
            "additionalContext": SOFT_MESSAGE.format(k=k),
        }}))
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception:
        sys.exit(0)
