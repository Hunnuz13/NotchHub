# MediaRemote Adapter

Source: https://github.com/ungive/mediaremote-adapter (commit 9e9dcbe), BSD 3-Clause License — see [LICENSE](LICENSE).
Copyright (c) 2025, Jonas van den Berg and contributors.

NotchHub uses it for the Now Playing card on macOS 15.4 and newer, where only Apple's own programs may read
what is playing. `build.sh` compiles `src/` into `MediaRemoteAdapter.framework` and bundles it with
`bin/mediaremote-adapter.pl`; NotchHub runs the script with the system's `/usr/bin/perl`.
Only the adapter's sources are kept here (plus the one test header they include, not its tests or build files), unchanged.
