# Unity CI runner

The Unity jobs run on one self-hosted runner. Without it they stay `queued`. They are `EditMode and PlayMode in Unity` (a pull request or a push to `main` that touches what the package holds, and every Wednesday), `Linux installer, every demo` (a pull request that touches the installer or a sample, and every Wednesday), and the benchmarks and phone builds in the workflows whose names start with `unity` (started by hand).

| | |
|---|---|
| Runner name | `tl-unity-llm` (the first step of every Unity job log, "Set up job", prints it) |
| Labels | `self-hosted`, `Linux`, `X64`, `unity` |
| Host | the owner's Linux machine (home folder `/home/runner`), the one with the licensed Unity editors under `~/Unity/Hub/Editor` (CI installs the newest Unity 7 there and uses it) |
| Runner folder | `~/actions-runner-tl` |
| Service | `actions.runner.IAFahim-tl.<runner name>.service`, the name `svc.sh` gives it |
| Environment | `~/actions-runner-tl/.env` and `.path` (`DOTNET_ROOT=$HOME/.dotnet` and `~/.dotnet` first on `PATH`: the mise `dotnet` wrapper finds no SDK) |

## Is it online

```
gh api repos/IAFahim/tl/actions/runners --jq '.runners[]|{name,status,busy}'
```

## Restart it

On the runner machine:

```
systemctl list-units --all 'actions.runner.*'
sudo systemctl restart actions.runner.IAFahim-tl.tl-unity-llm.service
journalctl -u actions.runner.IAFahim-tl.tl-unity-llm.service -n 50 --no-pager
```

If the first line lists nothing, try `systemctl --user` and `journalctl --user` without `sudo`.

The runner log of the last error is `~/actions-runner-tl/_diag/Runner_*.log`. If the Unity job fails at the licence, open the Editor once on that machine and sign in.

## Install it again (new machine or lost registration)

```
mkdir ~/actions-runner-tl && cd ~/actions-runner-tl
curl -fsSL -o r.tgz https://github.com/actions/runner/releases/download/v2.338.2/actions-runner-linux-x64-2.338.2.tar.gz && tar xzf r.tgz && rm r.tgz
./config.sh --unattended --url https://github.com/IAFahim/tl --token "$(gh api -X POST repos/IAFahim/tl/actions/runners/registration-token --jq .token)" --name tl-unity-llm --labels unity --replace
printf 'DOTNET_ROOT=%s/.dotnet\nUNITY_NO_AUTH_BROKER=1\n' "$HOME" >> .env
sudo ./svc.sh install "$USER" && sudo ./svc.sh start
```

Add `$HOME/.dotnet` to the front of the line in `.path` before starting the service.

Fork pull requests do not run here: the workflows guard the Unity jobs by repository, and the repo setting `fork-pr-contributor-approval` is `all_external_contributors`.

## Cold-start behaviour of the Burst-dependent tests

`eng/unity/test-com-tl-unity.sh` deletes the probe project's `Library/BurstCache` before every run, so Burst output of another branch cannot change a result (tl.unity#93). The tests that assert "ran as Burst" repeat their job for at most 10 s until the Burst version runs: `AJobChangesTheSpeedOfATimelineFromItsTlTimelineField`, `AJobStartsPausesAndResumesATimelineFromItsTlTimelineField` and `BurstSortTests`. On the runner they pass in the first run.

On a new machine they can fail once. Measured on 2026-11-11, on an earlier version of the script: after an assembly change the first editor session ran the managed copy of the job for at least 120 s, and the second session passed. Run the script again; a test that fails twice is a real failure.
