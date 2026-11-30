# Protobot Rebuilt V2, v2.0 Beta 2 (build 123)

**Bug fixes.**

- **Build together**: joining or sharing a build could fail with "A session for type: build is already registered" after an earlier shared build's connection dropped (the host closed Protobot or lost their connection). Protobot now lets go of the old session first, so you can join or share again without restarting. Online matches get the same fix.
