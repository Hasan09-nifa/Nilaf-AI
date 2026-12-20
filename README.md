# Nilaf Desktop v0.7.2

Experimental local Windows assistant. Python automation engine and C# desktop interface.

## Installation from source

Requires 64-bit Windows, Python 3.12, Windows PowerShell, the .NET Framework compiler and Windows metadata referenced in Build.ps1. Install Ollama separately for AI planning. Microsoft Office is optional for opening generated documents.

From the extracted source folder in PowerShell:

```powershell
python -m pip install -r requirements.txt
ollama pull qwen2.5:3b
powershell -NoProfile -File .\Build.ps1
```

Run `Nilaf.exe` directly, or use `Install.cmd` to install for the current user. Review the installer first: it creates desktop and login startup shortcuts and starts the application. The installer uses a process-scoped execution-policy bypass. No administrator access should be needed for the installer. Start Ollama if it is not already running.

Type a request and click Run. Enable voice to use Windows English speech recognition. Stop or Ctrl+Alt+F12 cancels execution. Test with non-sensitive files and verify results. Automation safeguards are not a security sandbox.

## Tests

Run `python test_planner.py`, `python test_routes.py`, `python test_desktop.py`, and `python test_agent.py` on Windows after building. Some tests require Windows desktop components and OCR. Sample.pdf is a synthetic test fixture.

## Example requests
Open Notepad and type "Hello. Nilaf keyboard control is working."
Open Downloads
Open Word
Open Edge
Open Calculator and calculate 1250*8+3500. Read the final result. Then open Notepad and prepare a professional expense report containing the calculation, total amount in KWD, today's date and the heading Monthly IT Expense Report.
Find the latest quotation PDF in Downloads, extract the prices and total, and open Word to prepare a summary.
Open https://www.microsoft.com
Inspect Calculator
Click One in Calculator
Create an Excel spreadsheet with columns Item and KWD, containing Black 26, Yellow 28, Magenta 28, Cyan 28 and Total 110.
Create a Word report titled IT Maintenance Report with five fictional completed maintenance tasks.
Find the file "Purchase Order.docx" in Downloads and replace the exact text "Old Supplier" with "New Supplier" in a new copy.

## Features and limitations
Direct commands bypass the model. General tasks use Qwen2.5:3b to generate up to 12 validated steps once; optional document summary or UI feedback may make further local calls. Models may fail or misunderstand. There is no cloud API. Arbitrary shell execution and consequential UI actions are not automated. The application can't control secure Windows prompts, locked desktops, or arbitrary elevated applications. Screen interaction is through Windows UI Automation labels, not a visual AI model; unidentified controls, browser forms, and specialized interfaces may fail. It is not an unrestricted Skydive replacement. Direct keyboard inputs are focus-checked; Calculator display is separately verified, with the arithmetic result available even if the UI display fails.
New documents are stored in Downloads\Nilaf Output with collision-safe names. Word replacements require exact unique text within one XML run and create a new copy; original files remain untouched. OCR may read digits incorrectly; check important numbers against originals. Excel text is written as literal text. Outlook drafts are EML files, not sent emails. No file or email is uploaded by this agent.
Windows OCR, C# build, dependency imports, numeric planning, safe Word edit and generated Word/Excel packages passed tests using synthetic files. Live model interaction, voice, full desktop controls and sign-in startup have not been tested in a live Windows session. Some apps or display languages may use different UI identifiers.

Planner repair: structured JSON schema is sent to Ollama; simple currency-labelled spreadsheet lists are parsed directly and totals are computed and checked. Exact screenshot prompt passed offline execution and workbook content tests. Online/local model response and interactive Excel launch are not verified in the sandbox.


## v0.7
Raised gradient buttons with hover and pressed states, a shaded voice orb, multiline command input and clearer task status. Browser routing follows the actual default or explicitly selected browser. Settings links support direct navigation; wallpaper changes choose a built-in Windows image, check policy and verify the resulting wallpaper path.
Browser regression tests, settings route tests and wallpaper policy tests passed with mock desktop operations. The compiled interface was rendered and inspected. Live scrolling and wallpaper changes still need testing in a live Windows session.
Try: Open https://www.microsoft.com, inspect the visible menu items, and scroll down twice.
Try: Change my desktop wallpaper to a built-in Windows wallpaper.
## v0.7.2
Fixes the website address validation for bare domains and adds direct Amazon search, current-user temporary folder size inspection, and listing the five most recently modified top-level Downloads PDFs. Amazon product comparison uses accessible page labels and a local model; price/rating associations must be verified, and incomplete readings are marked as failures instead of inventing values. The three exact example prompts passed automated planning, mock browser launch/comparison and synthetic folder tests. Browser rendering/real Amazon results are not live verified.Voice: enable the microphone first. Say "Hi Nilaf, close file manager" as a single phrase for supported common commands. For arbitrary requests, say "Hi Nilaf", wait for the greeting, then speak. File Explorer close sends a close request to one verified Explorer window, never the Windows shell process. The route and mock close passed tests; microphone recognition is not live verified.
