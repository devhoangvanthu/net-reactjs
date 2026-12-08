import json
import os
import urllib.request
from datetime import datetime, timedelta, timezone


def main():
    token = "1964364534798264504:hsiutYFEpjPgHxOnGKxaiMBUhPBRgaFJJNSHiFYWcBuyCljziOONxgVfVQFZTxGM"
    chat_id = "4b43c1935bd1b28febc0"
    repo_name = os.environ["REPO_NAME"]
    run_number = os.environ["RUN_NUMBER"]
    short_sha = os.environ["COMMIT_SHA"][:7]
    msg = os.environ["COMMIT_MSG"].strip()
    branch = os.environ["BRANCH"]
    author = os.environ["AUTHOR"]
    ts_raw = os.environ.get("TIMESTAMP", "")

    vn_tz = timezone(timedelta(hours=7))
    if ts_raw:
        dt = datetime.fromisoformat(ts_raw.replace("Z", "+00:00"))
        vn_time = dt.astimezone(vn_tz).strftime("%H:%M %d/%m/%Y")
    else:
        vn_time = datetime.now(vn_tz).strftime("%H:%M %d/%m/%Y")

    text = (
        "### ✅ NOTIF SUCCESS\n\n"
        f"## Service: {repo_name}\n"
        f"## Branch: {branch}\n"
        f"## Build: #{run_number}\n\n"
        f"## Commit `{short_sha}`:\n"
        f"**{msg}** at **{vn_time}** by **{author}**\n\n"
        "🎉 Code mới đã lên server!"
    )

    url = f"https://bot-api.zaloplatforms.com/bot{token}/sendMessage"
    payload = {
        "chat_id": chat_id,
        "parse_mode": "markdown",
        "text": text,
    }

    req = urllib.request.Request(
        url,
        data=json.dumps(payload).encode("utf-8"),
        headers={"Content-Type": "application/json"},
        method="POST",
    )

    with urllib.request.urlopen(req, timeout=15) as resp:
        print("Status:", resp.status)
        print("Response:", resp.read().decode("utf-8"))


if __name__ == "__main__":
    main()
