# OpNode 2

Open **OpNode2.slnx** in its own Visual Studio window and select **OpNode2** as the startup project. The app requires the .NET 11 Windows Desktop runtime. The Release executable is in src/bin/Release/net11.0-windows. Keep its adjacent files together.

## First use

* Start with a fresh MASTER. Right-click MASTER → **Add To**, enter Name and Value, then click **Add** or press Enter. The selected parent stays active for the next sibling. Repeat on a child to build a nested tree. Name validation follows the original editor rules. Imported keys remain untouched. **Null** distinguishes a missing value from empty text.
* **Password** masks a value as you type and requires protected saves. The name password is automatically sensitive regardless of case. Review [protection and recovery](main.opnode.document.protection.readme.md) before using private data.
* Right-click for Edit, Insert before, Get Node, Cut Node, Put Node In, Insert Node, Delete, attributes, namespaces, attachments and operations. Dragging copies a subtree. Double-click the Value pane for longer text. Right-click the master title for Add, Rename and Delete Master. The arrows move between masters.
* A math operation computes the selected parent's value from its children. Right-click → Operations → Math. **Minus** (Ctrl+M) starts with the first numeric child and subtracts subsequent values in stored order. A single operand keeps its sign. Earlier pWord versions started at zero. Editing an operand recalculates its path to the root. Clear Operations keeps the last result. Alphabetizing affects the view only. Find searches names, text and attributes. The command tab understands help, find, undo and operation names.
* **File → Open** edits a working copy. The default protected extension is **.opnode**. Earlier **.opn2** files still open with the same passphrase. Legacy **.pwd** remains available for unencrypted compatibility. The first Save requires a new destination. File → Save As also requires a new name. Subsequent Save prompts before replacing this session's output. The app does not automatically open pWord's last file. Undo retains up to 20 in-memory snapshots.
* To enable autosave, first save a **new protected .opnode** copy. Check **File → Autosave encrypted recovery copy**. The app saves a separate encrypted snapshot beside your new file. Open the recovery file manually with the same passphrase. It remains on disk after closing, even if you decline a manual save. See [recovery behavior](main.opnode.document.protection.readme.md#automatic-recovery-copies).
* The eye opens the last successfully exported document in its associated app. Imports do not change the remembered path. HTTP(S) links require confirmation.

## Build and test

Run in PowerShell from this folder. These commands use the installed SDK and already-populated local package cache. They require no changes to script execution policy.

~~~powershell
New-Item -ItemType Directory -Force .local/tmp | Out-Null
$env:DOTNET_CLI_HOME = "$PWD\.local"
$env:TEMP = $env:TMP = "$PWD\.local\tmp"
$env:NUGET_PACKAGES = "$PWD\.local\packages"
$env:NUGET_HTTP_CACHE_PATH = "$PWD\.local\http"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = "true"
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = "false"
dotnet restore OpNode2.slnx --source "$env:USERPROFILE\.nuget\packages" -p:NuGetAudit=false --disable-build-servers
dotnet build OpNode2.slnx -c Release --no-restore --disable-build-servers
dotnet test tests/OpNode2.Tests.csproj -c Release --no-build --no-restore --results-directory "$PWD\.local\results" --logger "trx;LogFileName=OpNode2.trx"
~~~

For the synthetic-only follow-up, add **-p:SyntheticOnly=true** to both the build and test commands and **--filter "FullyQualifiedName!~OlderTreeNodeDocumentation"** to the test command. The property suppresses copying the repository documentation fixture and the filter excludes its test. The synthetic older TreeNode test remains enabled.

These environment variables are process-local. Run them in a dedicated shell. Offline restore omits NuGet vulnerability checks. The application references the checkout's existing Newtonsoft.Json 13.0.2 net6.0 assembly read-only. Keeping the solution in this checkout preserves that relative path. The test runner uses existing MSTest 3.6.4 and Microsoft.NET.Test.Sdk 17.11.1 packages.

## Review by subject

Start with [the inventory](main.opnode.inventory.readme.md) and [verification](main.opnode.verification.readme.md). Then review contracts, node/math, document/pwd, JSON/XML, protection and the app separately. The solution uses SDK compile globs. A file such as lib/main.opnode.node.math.cs and its tests under tests share the same logical path. The final test or todo segment is the eventness marker. Project files, icons and binary fixtures retain conventional names.

Recur was initialized in this folder. The root overview also sees build and package files. Use **recur tree main** for project code, notes and tests. See [the recorded terminal tree](main.opnode.hierarchy.txt) and [trace results](recur.traces.txt). The trace transcript stays outside the main prefix so it cannot count its own matches. The trace IDs describe capabilities spanning handlers, codecs and tests. Their roles use keyword matching. Only the test runner gives execution results.

