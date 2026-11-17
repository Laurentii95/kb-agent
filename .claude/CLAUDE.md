# kb-agent

AI agent over your documents: a web UI for upload, users and role-based permissions, plus a headless API to embed it in external systems. The agent answers questions by searching only the documents the caller is allowed to see, and cites its sources.

## Engineering rules

The project follows a set of private engineering rules, kept in a private repository mounted at `.claude/project-rules/` (setup: `.claude/README.md`). They cover:

- architecture and security model;
- backend and frontend design;
- data and search;
- testing and quality;
- observability;
- delivery, infrastructure and releases;
- supply-chain security;
- dependencies and external providers;
- coding standards;
- the development workflow.

@project-rules/kb-agent/index.md
