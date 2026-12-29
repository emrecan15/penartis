# Penartis engineering rules

- Use Penartis and Emre Can in visible product and publisher metadata. Use Penartis – Screen Pen for the Store display name. Preserve existing penflow identifiers, executable, storage paths and repository URLs. Use penartis for distribution filenames.

- Keep one .NET 10 x64 WPF application and one xUnit project. Use native Windows APIs where needed and keep UI state separate from input, ink data, rendering and window management.
- Use one pen pipeline at a time. Preserve chronological samples, avoid idle loops and measure performance before adding rendering complexity.
- Store preferences and logs locally outside the repository. Keep dependencies minimal and avoid network services.
- Work on main and preserve origin. Restore, build Release and run all tests before one meaningful commit and push per completed phase. Never rewrite history or force-push.
- Keep README focused on setup and operation. Maintain PROJECT_SPEC.md for scope and PROGRESS.md for validation, limitations and next steps. Distinguish synthetic checks from physical hardware results.
