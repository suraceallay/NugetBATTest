# NuGet BAT Test (Prototype)

A prototype Build Acceptance Test (BAT) suite for validating NuGet packages (`.nupkg`) from a local drop folder.

## Prerequisites

* **.NET SDK** matching the test project's target framework
* **Windows** (for digital signature verification and Windows-specific checks)
* A downloaded NuGet drop archive (`.zip`)

## Setup

1. **Unzip the NuGet drop folder:**
   * Extract the downloaded NuGet drop `.zip` archive to a short local directory (for example, `D:\NuGetDrops\C1AndroidCn_11.0.20262.107-hotfix_2026v2_1`).
   * Unzipping individual `.nupkg` files is optional—the test can read `.nupkg` files directly, and extracting individual packages is only needed if you want to inspect their contents manually.

2. **Point `filePath` to the extracted folder holding the `.nupkg` files:**
   * Open the JSON configuration file and set `filePath` to the extracted folder containing the `.nupkg` files (not the `.zip` file itself).
   * Update the expected metadata fields to match the drop you are testing: