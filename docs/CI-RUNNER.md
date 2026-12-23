# Unity CI runner

The Unity jobs run on one self-hosted runner. Without it they stay `queued`. They are `com.tl.unity EditMode + PlayMode` (every push and pull request, and every Wednesday), `tl's Linux installer, every demo` (every Wednesday, and when a sample changes), `Unity Mono + EditMode + PlayMode` (the v3 gate) and the worker scaling benchmark (started by hand).

| | |
|---|---|
| Runner name | `tl-unity-unity-llm` (the first step of every Unity job log, "Set up job", prints it) |
| Labels | `self-hosted`, `Linux`, `X64`, `unity` |
| Host | the owner's Linux machine (machine name `llm`, home folder `/home/runner`), the one with the licensed Unity editors under `~/Unity/Hub/Editor` (CI installs the newest Unity 7 there and uses it) |
| Runner folder | `~/actions-runner-tl-unity` |
| Service | `actions.runner.IAFahim-tl.unity.<runner name>.service`, the name `svc.sh` gives it |
| Environment | `~/actions-runner-tl-unity/.env` and `.path` (`DOTNET_ROOT=$HOME/.dotnet` and `~/.dotnet` first on `PATH`: the mise `dotnet` wrapper finds no SDK and the v3 gate fails with "No .NET SDKs were found") |

## Is it online

```
gh api repos/IAFahim/tl.unity/actions/runners --jq '.runners[]|{name,status,busy}'
```

## Restart it

On the runner machine:

```
systemctl list-units --all 'actions.runner.*'
sudo systemctl restart actions.runner.IAFahim-tl.unity.tl-unity-unity-llm.service
journalctl -u actions.runner.IAFahim-tl.unity.tl-unity-unity-llm.service -n 50 --no-pager
```

If the first line lists nothing, the runner is a user service: use `systemctl --user` and `journalctl --user` without `sudo`.

The runner log of the last error is `~/actions-runner-tl-unity/_diag/Runner_*.log`. If the Unity job fails at the licence, open the Editor once on that machine and sign in.

## Install it again (new machine or lost registration)

```
mkdir ~/actions-runner-tl-unity && cd ~/actions-runner-tl-unity
curl -fsSL -o r.tgz https://github.com/actions/runner/releases/download/v2.338.2/actions-runner-linux-x64-2.338.2.tar.gz && tar xzf r.tgz && rm r.tgz
./config.sh --unattended --url https://github.com/IAFahim/tl.unity --token "$(gh api -X POST repos/IAFahim/tl.unity/actions/runners/registration-token --jq .token)" --name tl-unity-unity-llm --labels unity --replace
printf 'DOTNET_ROOT=%s/.dotnet\nUNITY_NO_AUTH_BROKER=1\n' "$HOME" >> .env
sudo ./svc.sh install "$USER" && sudo ./svc.sh start
```

Add `$HOME/.dotnet` to the front of the line in `.path` before starting the service.

Fork pull requests do not run here: the workflows guard the Unity jobs by repository, and the repo setting `fork-pr-contributor-approval` is `all_external_contributors`.

## Cold-start behaviour of the Burst-dependent tests

`eng/test-com-tl-unity.sh` deletes the probe project's `Library/BurstCache` before every run, so Burst output of another branch cannot change a result (#93). The tests that assert "ran as Burst" repeat their job for at most 10 s until the Burst version runs: `AJobChangesTheSpeedOfATimelineFromItsTlTimelineField`, `AJobStartsPausesAndResumesATimelineFromItsTlTimelineField` and `BurstSortTests`. On the runner they pass in the first run.

On a new machine they can fail once. Measured on 2026-11-11, on an earlier version of the script: after an assembly change the first editor session ran the managed copy of the job for at least 120 s, and the second session passed. Run the script again; a test that fails twice is a real failure.
