---
id: SYS-PREFERENCES
type: system
implementation: partial
reviewed_at: 2027-01-01
source_digest: 2119107252fcc5a82878a8f985b1ecacff70840fd8dcbb0997add5b4aa6490f5
review_interval_days: 30
sources: [server/PlayerPreferences.cs, server/Game.Preferences.cs, server/Combat.cs, server/Honors.cs, server/Game.Honors.cs]
tests: [K05, K06, W05, T39]
---
# Preferences

Store chat, HUD, settings, bars, both sets of own keys, holding and targeting per skill group and names of configurations per character. Game, chat and HUD settings require plain values, at most 3000 visited values, nesting depth at most seven and packed size at most 16384 bytes. The separate item bar accepts a MessagePack container prefix and a length of 1–4096 bytes for binary input or characters for string input. It is stored without interpreting its contents. Check the server log for rejected settings. Each mastery has five configurations. A new configuration begins as a copy. Inspect mouse assignments and separate item bars after a restart.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Preferences.md)

