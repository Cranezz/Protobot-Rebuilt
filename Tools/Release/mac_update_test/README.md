Tests the Mac app's updater on GitHub's Mac machines (we have no Mac). From this folder:

1. `python -I upload.py ProtobotRebuiltV2-mac.zip=NEW.zip ProtobotRebuiltV2-old.zip=OLDER.zip` puts both on a hidden draft release.
2. Set the build numbers in `mac-update-test.yml` (new build, and new build + 1 for the pretend one), then `bash pushbranch.sh mac-update-test.yml`.
3. `python -I look.py 100` shows the steps, the log and saves the screenshots to `out/`. About 6 minutes, when GitHub has a free Mac (it gave up once after 15); the Intel machine is slow: its steps can time out.
4. After: delete the draft release and the branch `mac-update-test`.
