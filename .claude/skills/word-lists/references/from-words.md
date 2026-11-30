# Mode a: words without translations

Input: words or phrases, one per line or separated by commas, pasted or in a file.

1. Split the input into items. Drop numbering, bullets, and empty items. Keep the user's order.
2. Detect the language (SKILL.md, Language detection) and decide which side the items are.
3. Translate each item. Choose the meaning a learner most likely needs; if the item is a homograph (`a bat`), pick the common meaning and list it in the report as unsure.
4. Add articles or infinitive markers on the side that lacks them (`cat` → `a cat` / `un chat`).
5. Remove duplicates after normalization.

Do not add words the user did not give, and do not drop words because they seem too easy.
