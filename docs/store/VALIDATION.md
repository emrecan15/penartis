# Penartis 1.0.2.0 candidate checks

## Package

The unsigned x64 package passed MakeAppx packing, payload checks and extraction. It contains the self-contained WPF runtime, Windows SDK projection, Store identity and publisher, `support.enabled`, desktop target 10.0.19041.0, mediumIL packagedClassicApp and one restricted capability, runFullTrust. There are no package framework dependencies. The startup task is disabled by default. All 23 focused customization tests passed, including isolated paths, startup decisions, support activation with a test callback, localized labels and Soft Amber defaults.

On this Windows 11 host, a separate test package built from the same payload with an unsigned test identity failed installation with 0x80073D2B (executable activation). Development registration failed with 0x80073CFF (sideloading policy). No trust or policy changes were made. Packaged launch, overlay, persistence, startup, duplicate activation and actual browser behavior remain unverified. The Windows App Certification Kit was unavailable. No WACK pass or certification is claimed.

## Approved media

Eight original 1920 × 1080 PNG captures meet the desktop size and format checks. They show the real WPF visuals over synthetic content without added marketing text. All three manifest logos match the original icon archive byte for byte. The optional 300 × 300 listing icon is omitted. Use the packaged artwork.

The approved thumbnail is a 1920 × 1080 PNG. The 298,841,593-byte MP4 has 48 seconds of 1080p60 progressive AVC1 High video, 4:2:0, CABAC, two B-frames and closed 30-frame GOPs. It targets 50 Mbps and measures 49.79 Mbps. The container runs 48.033 seconds. There is no age-rating graphic.

**Trailer exception.** The silent stereo 48 kHz AAC-LC stream was encoded with a 384 kbps target but measures 2.274 kbps. The [MP4 specifications](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images) list 384 kbps for stereo. Verify acceptance in Partner Center or omit the optional trailer until resolved. No re-encoding was performed. Neither the video nor the package has been submitted.
