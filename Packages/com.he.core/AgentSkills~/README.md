# Bundled Unity Agent Skills (`AgentSkills~/`)

This folder bundles the official **Unity Technologies Agent Plugin (`v0.1.9-beta`, 33 skills)** inside this repository so that cloning this single repo onto a new machine gives you both:
1. The **He Core Framework (`com.he.core`)** Unity 6 UPM package.
2. All **33 specialized Unity game-development AI agent skills**.

> **Why the trailing `~`?** Unity Package Manager automatically ignores folders ending with `~`, so importing `com.he.core` into any Unity project will never import skill files, generate `.meta` noise, or interfere with C# compilation.

---

## 1-Click Install on a New Machine

### Windows (PowerShell 5.1+ / 7+)
```powershell
# Install both global ~/.agents/skills AND ~/.gemini/config/plugins/unity
.\AgentSkills~\install-skills.ps1

# Preview without writing files
.\AgentSkills~\install-skills.ps1 -DryRun

# Install only the 33 skills globally
.\AgentSkills~\install-skills.ps1 -Target SkillsOnly

# Install only into a specific Unity project (.agents/skills)
.\AgentSkills~\install-skills.ps1 -ProjectDir "D:\Games\MyUnity6Game"
```

### macOS / Linux (Bash)
```bash
chmod +x ./AgentSkills~/install-skills.sh
./AgentSkills~/install-skills.sh

# Project-local install
./AgentSkills~/install-skills.sh --project "/path/to/MyUnity6Game"
```

---

## Included Unity Skills (33 Total)

| Category | Skills |
| :--- | :--- |
| **Project, CLI & Packages** | `new-unity-project`, `unity-cli`, `unity-package-management`, `generate-editor-search-query`, `build-live-game`, `asset-transformer-toolkit` |
| **Rendering, URP & Shaders** | `migrate-birp-to-urp`, `urp-postprocessing`, `validate-urp-render-graph-renderer-feature`, `shader-graph-create-custom-node` |
| **2D, Sprites & Tilemaps** | `2d-pixel-perfect`, `create-2d-physics`, `create-tile-palette-or-rule-tiles`, `craft-game-floors`, `manage-sprite-atlas`, `sprite-editor`, `sprite-segment-3x3grid` |
| **3D Physics & AI** | `physics-3d-collision`, `initialize-ai-navigation` |
| **UI & Text** | `ui`, `ui-ugui`, `ui-uitk`, `ui-imgui`, `build-gtk`, `optimize-text-mesh-pro` |
| **Audio & Localization** | `audio-setup-mixers`, `optimize-audio`, `localization` |
| **Multiplayer & Live Services** | `setup-multiplayer-services`, `setup-vivox-voice-chat`, `implement-in-app-purchases`, `levelplay-unity-integration` |
| **Web Optimization** | `optimize-web` |
