# ECHO engineering contract

Unity 6000.7.1f1, URP, Unity Input System, Unity Test Framework. Engineering owns the boot and game scenes, packages, project settings, scripts, tests and this contract. TRAE owns Assets/Echo/Art, Materials, Textures, AudioAssets, UI, Prefabs/Environment, Prefabs/Props, Scenes/ArtPreview.unity and ArtSource/Blender. Use feature/echo-art-ui for concurrent art work, with no shared scene or settings edits.

## Runtime

EchoGame runs session, save checkpoints, focus and screen navigation. EchoPlayer owns locomotion and camera. EchoWorld builds ten room instances from an authored grid graph. Campaign and RunState own validation, evidence, fragment and anchor rules. Interactable exposes Prompt and Use. EchoGame exposes a StateChanged event and read-only access to the current run via snapshots. The runtime UI is owned by engineering until replacement is agreed.

Room root is the floor center. +Y is up and +Z is forward. Nodes are two 4 m cells wide and two deep, with centers on an 8 m pitch. Clear walls are 3 m high. Doors are 1.60 m wide and 2.25 m high. Cardinal sockets are centered on walls at floor level facing outward. Both adjoining rooms must expose matching sockets. Keep colliders and visuals separate when replacing a room. Preserve IDs and meta GUIDs. Wall plaques and interactable colliders need a clear ray from about 2 m away.

Committed variant IDs, layout revision and run seed reconstruct the same layout on load. Flag arrays are indexed by stable room/anchor identifiers. Schema migrations must preserve awarded fragments and the checkpoint. Extra art details must never obscure evidence, alter colliders or change puzzle answers. Each required sound cue has receiver bars or a text equivalent.

## Acceptance

Check at least 100 seeds, gate reachability, all classification types, reward replay, backup recovery and muted completion. Check movement against wall and doorway collision, interaction range, pause, continue and exit in Play Mode. Provide an importable prefab or FBX with scale, texture ownership and collider guidance in TRAE_HANDOFF.md.
