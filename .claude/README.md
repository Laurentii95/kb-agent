# Claude instructions

`CLAUDE.md` is the public index of the instructions used by Claude Code. The instruction files themselves live in a **private** repository, mounted here as a git submodule at `.claude/project-rules/`. Without access to that repository the submodule stays empty; the project builds and runs without it.

## Clone with the rules

```bash
git clone --recurse-submodules https://github.com/Laurentii95/kb-agent.git
```

Already cloned without the submodule:

```bash
git submodule update --init
```

Make `git pull` and `git switch` update the submodule too (once per clone):

```bash
git config submodule.recurse true
```

## Change a rule

The submodule is checked out at a fixed commit (detached HEAD). Before editing, switch to its branch:

```bash
cd .claude/project-rules
git switch main
git pull
# edit the files under kb-agent/
git add .
git commit -m "docs: <what changes in the rules>"
git push
cd ../..
```

Then record the new rules commit in kb-agent (the submodule pointer):

```bash
git add .claude/project-rules
git commit -m "docs: update rules"
```

## Get rule changes made elsewhere

```bash
git submodule update --remote .claude/project-rules
git add .claude/project-rules
git commit -m "docs: update rules"
```

## First-time setup (already done once)

```bash
# in the rules repository: publish the rule files
cd <path>/project-rules
git add .
git commit -m "docs: add kb-agent rules"
git push

# in kb-agent: add the submodule and commit only the public files
cd <path>/kb-agent
git submodule add https://github.com/Laurentii95/project-rules.git .claude/project-rules
git add .gitignore .gitmodules .claude/CLAUDE.md .claude/README.md .claude/project-rules
git commit -m "docs: add claude index and private rules submodule"
git push
```
