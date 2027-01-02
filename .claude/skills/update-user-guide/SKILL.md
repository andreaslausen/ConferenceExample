---
name: update-user-guide
description: Bring the user guide (user-guide/Benutzerhandbuch.md, its screenshots and the HTML) up to date with the application, and open a pull request for it.
disable-model-invocation: true
---

Update the German user guide in `user-guide/` so that it describes the application as it behaves today. Invoking
this skill is the explicit request to commit, push and create a pull request for that update, and to open issues for
the bugs you find on the way. Talk to the user in German.

The guide is `user-guide/Benutzerhandbuch.md` with the pictures in `user-guide/screenshots/`.
`Benutzerhandbuch.html` is generated from both, never edit it. `Gap-Analyse.md` and the `gap-*.png` pictures
belong to the gap analysis and are not part of this skill.

## 1. Find out what changed

The comment `<!-- geprueft-bis: <commit> -->` in the guide names the state of the application at the last walk-through.
Commits that only edit the guide do not move it.

```bash
base=$(sed -n 's/^<!-- geprueft-bis: \([0-9a-f]*\) -->$/\1/p' user-guide/Benutzerhandbuch.md)
git log --oneline "$base"..HEAD
git diff --stat "$base"..HEAD -- src/frontend/src src/backend openapi.json .agents/product.md
```

If the comment is missing or git does not know the commit (in a shallow clone, run `git fetch --unshallow` first),
check the whole guide.

Read the diff of everything a user can notice: pages, labels, messages (`src/frontend/src/shared/lib/apiError.ts`),
rules and limits, statuses, permissions. If there is nothing of that kind, say so and stop, unless the user asked to
check the guide anyway.

The diff only says where to look. Code is not proof of what the user sees: the guide states only what you have seen
in the running application.

## 2. Start the application with empty data

Use a database of its own, so that the pictures show no leftovers and no local data has to be deleted.

Start MongoDB. On a developer machine that is `./scripts/dev-start.sh`. A Claude Code cloud session has no
`docker-compose`, and the keyfile has to belong to the user of the container:

```bash
[ -f scripts/mongo-keyfile ] || openssl rand -base64 756 > scripts/mongo-keyfile
chmod 400 scripts/mongo-keyfile && chown 999:999 scripts/mongo-keyfile
docker compose up -d mongodb
until [ "$(docker inspect -f '{{.State.Health.Status}}' conference-mongodb)" = healthy ]; do sleep 3; done
```

Then run backend and frontend in the background:

```bash
Database__MongoDB__DatabaseName="user_guide_$(date +%s)" \
  dotnet run --project src/backend/API/ConferenceExample.API --launch-profile http   # http://localhost:5185
cd src/frontend && npm run dev                                                      # http://localhost:5173
```

## 3. Walk through the whole flow in the browser

Drive the application with Playwright (Chromium), with a script in a temporary directory, not in the repository. Go
through the complete flow of the guide from registration to the public program, even if only one step changed: every
screenshot depends on the state built up before it.

- Same format as the existing pictures: viewport 1280×800 with `deviceScaleFactor: 2`, full page where the existing
  picture is taller than 1600 px; the smartphone picture 390×844 with `deviceScaleFactor: 3`. Locale `de-DE`, time
  zone `Europe/Berlin`. The locale alone leaves date and time fields in US format: also launch the browser with
  `env: { ...process.env, LANG: 'de_DE.UTF-8', LANGUAGE: 'de_DE', LC_ALL: 'de_DE.UTF-8' }`.
- Some confirmations are native `window.confirm` dialogs, which Playwright dismisses unless the script accepts them.
- Same story as the existing pictures: look at them and reuse accounts, conference, talk types, rooms, talks and
  names. The conference dates must be in the future; keep the ones in the pictures as long as they are.
- Also try what the guide claims about refusals: disabled buttons, error messages, confirmation dialogs, and every
  limitation marked **Einschränkung** or **Achtung, Fehler**. Remove a warning only when you have seen that the problem
  is gone.
- What you cannot trigger in the browser (such as an expiring deadline) stays as it is unless the diff changed it;
  name it in your report.

Take the new pictures into the temporary directory first and compare each with its predecessor. Copy over only those
whose content differs (today's date, a notification that happens to be showing or a focus ring do not count), so that the pull request shows real changes. Add a picture for a new page or dialog, delete
the ones the guide no longer uses.

## 4. Update the text

- Keep structure and tone: German, "du", numbered steps, UI labels in **bold** and messages in „…“, both exactly as
  they appear on screen. Describe what the user does and sees, not how it is implemented.
- `build.py` renders only part of Markdown: headings `#` to `####`, paragraphs, flat lists, tables, quotes, images,
  code blocks, **bold** and `code`. No links, italics or nested lists.
- Set the date in "Hinweis zum Stand" to the day of your walk-through, and the commit in `geprueft-bis` to
  `git merge-base HEAD origin/main`, which survives however the pull request is merged. Only after a walk-through.
- Keep the notes marked **Einschränkung** in the text and "Anhang A" consistent with each other, and section numbers
  that are referred to ("Abschnitt 6") correct.

## 5. Build and check

```bash
python3 user-guide/build.py   # fails on a missing picture
for f in user-guide/screenshots/[0-9]*.png; do
  grep -q "screenshots/$(basename "$f")" user-guide/Benutzerhandbuch.md || echo "unused: $f"
done
```

Look at every new picture and at the changed places in the HTML. Then stop the processes you started.

## 6. Issues for bugs

Open a GitHub issue for every bug of the application (or of `build.py`) that you notice while writing or updating the
guide; do not fix it here. First search the open and closed issues, and open none for what one already covers. Only
for concrete findings, not for matters of taste or gaps that `.agents/product.md` describes as deliberate. Write the
issue in German: what you did, what you expected, what happened, and whether you reproduced it in the running
application or only read it in the code. The repository is public, so tell the user about a security vulnerability
instead of filing it.

## 7. Pull request and report

Commit the changes under `user-guide/` on a branch of its own and create the pull request as the `pr-description`
skill says.

In your final message, name what you changed in the guide, what you could not check, the bugs with their issues, and
where `Gap-Analyse.md` no longer matches what you saw.
