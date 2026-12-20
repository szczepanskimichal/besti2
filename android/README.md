# BESTI for Android

The Android app is a Trusted Web Activity (TWA): it opens https://bestiapp.no full screen in Chrome,
so every deploy of the website is in the app at once. A new app version is only needed when the
icon, name or colours change.

- `twa-manifest.json` - app settings (package `no.bestiapp.app`). Bubblewrap generates the Android project from it.
- `create-upload-key.sh` - creates the upload key once, outside the repo (`../../besti-android-nokkel/`).
- `/.well-known/assetlinks.json` (web/src/app/.well-known) proves the app belongs to bestiapp.no.
  It reads the key fingerprints from `ANDROID_CERT_SHA256` in /opt/besti/.env.

Build (from this folder, needs `npm i -g @bubblewrap/cli`):

    bubblewrap update --skipVersionUpgrade
    bubblewrap build --skipPwaValidation

Upload `app-release-bundle.aab` to Google Play Console. For the next version raise
`appVersionCode` (+1) and `appVersionName` in twa-manifest.json first.
