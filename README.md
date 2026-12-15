# WinForms Notepad

A lightweight, classic desktop text editor built with C# and .NET Windows Forms. Designed to replicate and enhance standard Windows Notepad functionality with essential editing, search, and navigation features.

## Features

* **File Management:** Create new files, open existing `.txt` documents, save changes, and use "Save As" with unsaved-changes prompts.
* **Edit Operations:** Multi-level Undo and Redo, Cut, Copy, Paste, Delete, and Select All.
* **Search & Replace:** Find specific text, Find Next / Find Previous occurrences, and Replace or Replace All.
* **Navigation:** Jump directly to a specific line number using the **Go To Line** dialog.
* **Customization:** Toggle Word Wrap and customize editor font styles and sizes.

## Tech Stack

* **Language:** C#
* **Framework:** .NET / Windows Forms (WinForms)
* **IDE:** Visual Studio

## Getting Started

### Prerequisites

* Windows OS
* [.NET SDK](https://microsoft.com) (or Visual Studio with the **.NET desktop development** workload installed)

### Installation & Running

1. **Clone the repository:**
   ```bash
   git clone https://github.com
   ```
2. **Navigate to the project folder:**
   ```bash
   cd WinForms-Notepad
   ```
3. **Open and Run:**
   * Double-click `Notepad.slnx` (or `.sln`) to open it in Visual Studio, then press **F5** to build and run.
   * Alternatively, run via the .NET CLI:
     ```bash
     dotnet run --project Notepad/Notepad.csproj
     ```

## License

This project is open-source and available under the [MIT License](LICENSE).
