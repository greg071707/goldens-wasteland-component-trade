# GW Wasteland S4 planet, PC version with working water

`mod/Data/Scripts/GwWater/` is a mod script (session component) that does what the GwWater Torch plugin does:
things float on the planet's sea and water drag slows them down. It is added to the planet mod to make a
PC-only mod.io listing (Xbox can't run mod scripts, so the Xbox listing stays data-only).

- `planetdata/` holds only the planet's Data and Models (no textures) from 0.9, for the CI test.
- `test/` is a CI-only self-test (never shipped): it spawns the planet on a dedicated server, drops test
  rafts in the sea and checks they float. Workflow: `.github/workflows/test-gwwater-pc.yml`; results are
  pushed to branch `gwwater-pc-ci-out`.
