# Design documents

| Document | Covers |
|---|---|
| [Application](application/README.md) | Sign-in flow, API contract, sessions, UI pages |
| [Database](database/README.md) | Tables, data types, diagrams, rules, tenant isolation |

## Documentation as a web page

`design/index.html` shows every README in this repository as one page, with a tab for each. It works offline: download or clone the repository and open the file in a browser. GitHub itself shows only its source code.

The README files are the source, so never edit `index.html` by hand. After changing a README, rebuild it:

```bash
cd design/html-build
npm ci
npm run build
```

This needs Node.js and Google Chrome. Outside macOS, set `PUPPETEER_EXECUTABLE_PATH` to Chrome's location. To add a document, add a tab in `html-build/build.mjs`.

## Keeping documents current

Update the relevant document in the same pull request as the change it describes. Add a `backend/` or `frontend/` folder here when either needs its own design.
