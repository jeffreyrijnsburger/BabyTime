# Contributing to BabyTime

Contributions to the web app, Android app, translations, tests and documentation are welcome.

## Report a problem or suggest an improvement

Open an issue with the app version and platform, what happened and what you expected. For a bug, include steps to reproduce it with sample data. Use a demo account when attaching screenshots or logs.

## Send a pull request

1. Fork the repository and create a branch from `main`.
2. Make a focused change. Follow the setup instructions to run the app locally. [Project README](README.md)
3. Run the existing tests. For changes to Android, build the APK and describe how you tested it. If you change a screen, attach a screenshot using fictional data. [Android build guide](BabyTime.Android/README.md)
4. Open a pull request against `main`. Explain what changed, why it is useful and what you verified.

Use a separate PostgreSQL test instance for integration tests. See [running the tests](README.md#run-the-tests).

## AI assistance

You are welcome to use AI tools for code, tests, translations and documentation. Review the result, check the relevant licenses, and verify that the change works. Keep credentials, private family records and identifying screenshots out of prompts and pull requests.
