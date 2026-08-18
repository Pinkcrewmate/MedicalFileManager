
# Medical File Manager — Bachelor's Thesis

An educational desktop application for managing patient files, synchronizing clinical data to Google Drive, and viewing DICOM medical images. Implemented with WPF and MVVM on .NET 8.

## Quick summary

- Problem addressed: reliably store, view and synchronize medical files (including DICOM) between a local workstation and Google Drive while preserving metadata and history.
- Solution highlights: a WPF desktop client with a local SQLite store, robust synchronization logic (hash-based change detection), Google Drive OAuth integration, and a DICOM viewer supporting multi-frame studies.

## Key features

- Patient and file management (create, search, attach files)
- Local persistence using SQLite + Entity Framework Core
- Hash-based synchronization and conflict-safe uploads to Google Drive
- OAuth 2.0 authentication (desktop client flow)
- DICOM viewing with multi-frame navigation and metadata display (fo-dicom)
- Sync history and operation logging for traceability

## Technical stack

- Language: C# (.NET 8)
- UI: WPF (MVVM)
- Persistence: SQLite via Entity Framework Core
- Cloud: Google Drive API (OAuth 2.0)
- DICOM: fo-dicom
- Patterns: Dependency Injection, async/await for responsiveness

## Design & notable implementation details

- MVVM separation: Views, ViewModels, services, and repositories.
- Synchronization uses file hashing to detect new or modified files and uploads only changed content to minimize bandwidth and avoid duplicates.
- Google Drive integration follows the recommended OAuth desktop flow and keeps user tokens local (tokens and credentials are excluded from source control).
- DICOM viewer supports multi-frame files and surfaces key metadata (patient, study, modality) for quick inspection.


## Run locally

Prerequisites: Windows, Visual Studio (2022/2026) or `dotnet` SDK 8, Internet access to use Google Drive features.

1. git clone
2. Open `Sync - Proiect de licenta.sln` in Visual Studio or run `dotnet restore` from the solution folder.
3. (Optional, required for Google Drive) Create OAuth credentials in Google Cloud Console and save the JSON as `Resources/credentials.json`.
4. Build and run the solution.

Notes:
- Authentication tokens and local database files are excluded from the repository. The app will create a local SQLite database at first run.
- Google Drive functionality will be disabled if `credentials.json` is not provided.


Disclaimer: This application is an academic prototype and is not intended for clinical use.
