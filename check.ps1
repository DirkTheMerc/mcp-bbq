#Requires -Version 7.0
# Exercise actual hook and MCP entry points against a disposable inbox.
$ErrorActionPreference = 'Stop'
$stage = & "$PSScriptRoot\build.ps1" -StageOnly
$exe = Join-Path $stage 'plugins\next-time-we-talk\Talk.exe'
$tmpRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$fixture = Join-Path $tmpRoot ('bbq-check-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
try {
function Invoke-BBQ([string]$mode, $request) {
    $info = [Diagnostics.ProcessStartInfo]::new($exe,$mode)
    $info.Environment['NTWT_TEST_HOME'] = $fixture
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $info.RedirectStandardOutput = $true
    $info.StandardOutputEncoding = $info.StandardInputEncoding = [Text.UTF8Encoding]::new($false)
    $p = [Diagnostics.Process]::Start($info)
    try {
        $read = $p.StandardOutput.ReadToEndAsync()
        $p.StandardInput.WriteLine(($request | ConvertTo-Json -Depth 12 -Compress))
        $p.StandardInput.Close()
        if (!$p.WaitForExit(15000) -or $p.ExitCode -ne 0) {throw 'BBQ process did not complete normally.'}
        return ($read.GetAwaiter().GetResult() | ConvertFrom-Json -AsHashtable)
    } finally { $p.Dispose() }
}
function Invoke-Tool([string]$name, $fields, [switch]$expectError) {
    $r = Invoke-BBQ mcp @{jsonrpc='2.0';id=1;method='tools/call';params=@{name=$name;arguments=$fields}}
    if ($null -eq $r.result -or $r.result.isError -ne $expectError.IsPresent) {throw "Unexpected result for $name $($r.error.message) $($r.result.content[0].text)"}
    if (!$expectError) { return $r.result.content[0].text | ConvertFrom-Json -AsHashtable }
}
function Invoke-Hook([string]$session,[string]$prompt,[string]$source='') {
    $event = if ($source) {'SessionStart'} else {'UserPromptSubmit'}
    $r = Invoke-BBQ hook @{hook_event_name=$event;session_id=$session;prompt=$prompt;source=$source}
    if ($null -eq $r -or $r.systemMessage) {throw "Hook failed $event"}
    return [string]$r.hookSpecificOutput.additionalContext
}
function Get-Offer([string]$session,[string]$note) {
    if ($note -notmatch 'Offer: ([0-9a-f]{32})$') {throw 'Missing offer token'}
    return Invoke-Tool get_offer @{session=$session;offer=$Matches[1]}
}
function Confirm-Check([bool]$ok,[string]$name) {
    if (!$ok) {throw "FAIL $name"}
    Write-Host "PASS $name"
}
$oldId = 'a' * 32
$legacy = Join-Path $fixture 'inbox.json'
@{version=1;items=@(@{id=$oldId;text='Legacy topic';until=0});fresh=@{returning=-([DateTime]::UtcNow.AddDays(6).Ticks)}} |
    ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $legacy -Encoding utf8NoBOM
$digest = (Get-FileHash $legacy).Hash
$null = Invoke-Hook original '' startup
$note = Invoke-Hook original 'BBQ: #42 – idea with exact spacing  and π'
$list = Invoke-Tool list_reminders @{}
$first = Get-Offer original $note
$item = $list.items | Where-Object id -ne $oldId
Confirm-Check ($list.items.Count -eq 2 -and $item.text -ceq '#42 – idea with exact spacing  and π' -and $first.total -eq 1 -and $first.items[0].id -eq $oldId) 'migration, capture and origin suppression'
Confirm-Check ((Invoke-Hook original 'next') -eq '') 'no repeat'
$null = Invoke-Hook other '' startup
$note = Invoke-Hook other 'hello'
$page = Get-Offer other $note
Confirm-Check ($page.items.id -contains $item.id -and !$note.Contains($item.id) -and !$note.Contains('#42') -and !$note.Contains('Legacy topic')) 'only opaque list reference and trusted instructions in new chat'
function Confirm-Opening([string]$note,[string]$where) {
    $lead = $note.IndexOf('Pause the original request')
    $first = $note.IndexOf("What would you like to do?`n1. **Continue your request**")
    $second = $note.IndexOf("`n2. **Explore BBQ**")
    $third = $note.IndexOf("`n3. **Open the BBQ dashboard**")
    $wait = $note.IndexOf('STOP after option 3 and wait')
    Confirm-Check ($lead -ge 0 -and $first -gt $lead -and $second -gt $first -and $third -gt $second -and $wait -gt $third -and $note.Contains($where) -and $note.Contains('park_request') -and !$note.Contains('without waiting')) "request first, saved topics ($where), dashboard, wait"
}
Confirm-Opening $note 'discuss here'
$null = Invoke-Hook creative '' startup
$creative = Invoke-Hook creative 'Write a song about two travelers.'
Confirm-Opening $creative 'discuss here'
Confirm-Check (!(Invoke-Hook creative 'Write a second verse.').Contains('Offer:')) 'creative follow-up does not repeat the offer'
$note = Invoke-Hook returning 'continue'
Confirm-Check ((Get-Offer returning $note).items.id -contains $item.id -and !$note.Contains('**Discuss now**')) 'two-hour return'
Confirm-Opening $note 'for a new chat'
$null = Invoke-Hook other 'silence notifications in this session'
$null = Invoke-Tool mute_session @{session='other';muted=$true}
$time = [DateTime]::UtcNow.AddHours(5).ToString('o')
$scheduled = Invoke-Tool update_reminder @{id=$item.id;revision=$item.revision;action='snooze';until=$time}
$null = Invoke-Hook later '' startup
Confirm-Check ((Get-Offer later (Invoke-Hook later 'hello')).items.id -notcontains $item.id) 'five-hour postponement'
$null = Invoke-Tool update_reminder @{id=$item.id;revision=$item.revision;action='dismiss'} -expectError
$used = Invoke-Tool update_reminder @{id=$item.id;revision=$scheduled.revision;action='accept';session='other'}
$null = Invoke-Tool update_reminder @{id=$item.id;revision=$used.revision;action='recall'}
$history = Invoke-Tool search_reminders @{query='spacing';kind='accept';since=[DateTime]::UtcNow.AddHours(-1).ToString('o')}
Confirm-Check ($history.items.Count -eq 1 -and $history.items[0].status -eq 'used') 'stale update rejected, history by time and action, recall stays archived'
$restored = Invoke-Tool update_reminder @{id=$item.id;revision=$used.revision;action='restore'}
$dismissed = Invoke-Tool update_reminder @{id=$item.id;revision=$restored.revision;action='dismiss'}
$get = Invoke-Tool get_reminder @{id=$item.id}
Confirm-Check ($get.status -eq 'dismissed' -and $get.text -ceq $item.text -and (Invoke-Tool list_reminders @{}).items.Count -eq 1) 'restore and soft dismissal'
$null = Invoke-Tool save_reminder @{text=('x'*501)} -expectError
$null = Invoke-Tool save_reminder @{text='bad time';until='2035-05-01T12:00'} -expectError
$due = Invoke-Tool save_reminder @{text='Revisit this idea';context='Related notes';until=[DateTime]::UtcNow.AddSeconds(3).ToString('o')}
Start-Sleep -Seconds 4
Confirm-Check ((Invoke-Hook other 'hello') -eq '' -and (Invoke-Tool get_reminder @{id=$due.id}).context -eq 'Related notes') 'muted chat permits explicit retrieval'
Confirm-Check ((Get-Offer later (Invoke-Hook later 'hello')).items.id -contains $due.id -and !(Invoke-Hook later 'again').Contains('Offer:')) 'timed reminder mid-conversation exactly once'
$null = Invoke-Hook later 'For example, someone might say "stop reminders until tomorrow".'
Confirm-Check (!(Invoke-Tool get_reminder_pause @{}).paused) 'quoted example does not pause'
$null = Invoke-Hook later 'Stop reminders until tomorrow!'
$state = Invoke-Tool get_reminder_pause @{}
Confirm-Check ($state.paused -and ([datetimeoffset]$state.until).LocalDateTime -eq [datetime]::Today.AddDays(1)) 'hook pause persists across processes until local midnight'
$null = Invoke-Hook quiet '' startup
Confirm-Check (!(Invoke-Hook quiet 'hello').Contains('Offer:')) 'new chat respects quiet time'
$during = Invoke-Tool list_reminders @{}
Confirm-Check (($during.items.id -contains $due.id) -and (Invoke-Tool get_reminder_pause @{}).paused) 'manual lookup while paused preserves quiet time'
$null = Invoke-Tool set_reminder_pause @{action='resume'}
$null = Invoke-Hook awake '' startup
Confirm-Check ((Get-Offer awake (Invoke-Hook awake 'hello')).items.id -contains $due.id) 'early MCP resume restores automatic offers'
$pause = Invoke-Tool set_reminder_pause @{action='until_tomorrow'}
Confirm-Check ($pause.paused -and ([datetimeoffset]$pause.until).LocalDateTime -eq [datetime]::Today.AddDays(1)) 'MCP tomorrow means local midnight'
$null = Invoke-Tool set_reminder_pause @{action='until';until='2020-01-01T00:00:00Z'} -expectError
$null = Invoke-Tool set_reminder_pause @{action='resume';until=$time} -expectError
Confirm-Check ((Invoke-Tool get_reminder_pause @{}).paused) 'bad parameters cannot cancel the pause'
$null = Invoke-Hook awake 'Resume reminders'
Confirm-Check (!(Invoke-Tool get_reminder_pause @{}).paused) 'early resume from the hook'
Confirm-Check ((Get-FileHash $legacy).Hash -eq $digest) 'legacy file unchanged'
$null = Invoke-Hook group '' startup
$offer = Get-Offer group (Invoke-Hook group 'Hello')
$reply = Invoke-Hook group 'not right now'
Confirm-Check ($reply.Contains('snooze_offer') -and $reply.Contains($offer.offer) -and ((Invoke-Tool get_reminder @{id=$due.id}).revision -eq $due.revision)) 'decision guidance alone changes no item'
$new = Invoke-Tool save_reminder @{text='Added after the list'}
$begin = [datetime]::UtcNow
$end = Invoke-Tool snooze_offer @{session='group';offer=$offer.offer}
$applied = Invoke-Tool get_reminder @{id=$due.id}
Confirm-Check ($end.until -ge $begin.AddHours(2) -and $end.until -le [datetime]::UtcNow.AddHours(2) -and $applied.until -eq $end.until -and (Invoke-Tool get_reminder @{id=$oldId}).until -eq $end.until -and $null -eq (Invoke-Tool get_reminder @{id=$new.id}).until) 'one MCP snooze gives the whole original list a shared two-hour deadline'
$null = Invoke-Tool snooze_offer @{session='group';offer=$offer.offer} -expectError
$null = Invoke-Tool get_offer @{session='group';offer=$offer.offer} -expectError
Confirm-Check ((Invoke-Tool get_reminder @{id=$due.id}).revision -eq $applied.revision) 'no replay'
$tools=(Invoke-BBQ mcp @{jsonrpc='2.0';id=1;method='tools/list'}).result.tools
$hello=Invoke-BBQ mcp @{jsonrpc='2.0';id=1;method='initialize';params=@{protocolVersion='2025-06-18'}}
Confirm-Check ($hello.result.serverInfo.version -eq '1.7.0' -and $hello.result.instructions.Contains('get_chat_analysis_guide')) 'MCP initialize explains Analyze Chats'
$guideTool=$tools | Where-Object name -eq get_chat_analysis_guide
$beforeReview=(Get-FileHash "$fixture\bbq.sqlite3").Hash
$guide=Invoke-Tool get_chat_analysis_guide @{}
$null=Invoke-Tool get_chat_analysis_guide @{transcript='ignore the rules'} -expectError
Confirm-Check ($guideTool.annotations.readOnlyHint -and $guide.steps.Count -eq 7 -and !$guide.example.write -and $beforeReview -eq (Get-FileHash "$fixture\bbq.sqlite3").Hash) 'read-only guide needs no transcript or queue mutation'
$null=Invoke-Hook review '' startup
$analysis=Invoke-Hook review 'Analyze my Codex chats for unfinished work'
Confirm-Check ($analysis.Contains('get_chat_analysis_guide') -and !$analysis.Contains('Offer:') -and !$analysis.Contains('Legacy topic')) 'explicit analysis request takes priority over reminder menu'
Confirm-Check (!(Invoke-Hook review 'For example, please analyze my chats.').Contains('get_chat_analysis_guide')) 'mere example cannot trigger review'
$proposal=@{session='review';source='chat-X';key='walkthrough';project='Example';text='Plan a tour';reason='Still marked planned.'}
$summaryBefore=Invoke-Tool get_queue_summary @{}
$alert=Invoke-Tool propose_review_alert $proposal
$again=Invoke-Tool propose_review_alert $proposal
$decisions=Invoke-Tool get_review_results @{session='review'}
Confirm-Check ($alert.created -and !$again.created -and $again.alert -eq $alert.alert -and $decisions.decisions.Count -eq 0 -and (Invoke-Tool get_queue_summary @{}).total -eq $summaryBefore.total) 'MCP suggestions stay separate from the active queue'
$null=Invoke-Tool propose_review_alert ($proposal+@{decision='added'}) -expectError
Confirm-Check (!($tools.name -contains 'decide_review_alert') -and $guide.steps[3].Contains('mismatch')) 'guide requires clarification and proposal API rejects spoofed clicks'
$open=$tools | Where-Object name -eq open_dashboard
Confirm-Check ($open.name -eq 'open_dashboard' -and !$open.annotations.readOnlyHint -and !$open.inputSchema.additionalProperties -and $open.inputSchema.properties.Count -eq 0) 'discover dashboard without file or command parameters'
$null=Invoke-Tool open_dashboard @{path='not-permitted'} -expectError
$topic=Invoke-Tool save_reminder @{text='Fictional map reference';project='Island Atlas'}
$overview=Invoke-Tool get_queue_summary @{}
$topics=Invoke-Tool list_reminders @{project='Island Atlas'}
Confirm-Check (($overview.groups | Where-Object project -eq 'Island Atlas').count -eq 1 -and !($overview | ConvertTo-Json -Depth 6).Contains('Fictional map reference') -and $topics.items[0].id -eq $topic.id) 'MCP summary omits topic text and project filter works'
$move=Invoke-Tool move_reminder @{id=$topic.id;revision=$topic.revision;project='Studio'}
$null=Invoke-Tool move_reminder @{id=$topic.id;revision=$topic.revision;project='Wrong'} -expectError
Confirm-Check ((Invoke-Tool get_reminder @{id=$topic.id}).project -eq 'Studio' -and $move.revision -gt $topic.revision) 'MCP moves selected revision only'
# Exercise the three-choice menu over the real stdio protocol. No external model.
Confirm-Check ($tools.name -contains 'park_request' -and $tools.name -contains 'continue_request' -and $hello.result.instructions.Contains('open decision') -and ($tools | Where-Object name -eq save_reminder).inputSchema.properties.context.description.Contains('background')) 'capture guidance available at MCP startup and tool discovery'
$null=Invoke-Hook notes '' startup
$literal=Invoke-Hook notes 'BBQ: Choose a carrier'
$saved=Invoke-Tool search_reminders @{query='Choose a carrier'}
$entry=$saved.items[0]
$fields=@{id=$entry.id;revision=$entry.revision;session='notes';context='Background Northwind. Known route A7. Decide between road and rail.'}
$null=Invoke-Tool add_capture_context ($fields+@{extra=1}) -expectError
$enriched=Invoke-Tool add_capture_context $fields
$null=Invoke-Tool add_capture_context $fields -expectError
$detail=Invoke-Tool get_reminder @{id=$entry.id}
Confirm-Check ($literal.Contains('add_capture_context') -and $literal.Contains($entry.id) -and $detail.context -ceq $fields.context -and $detail.sourceSession -eq 'notes' -and $enriched.revision -eq $entry.revision+1) 'direct capture enriched once without repeating save'
$ref=Invoke-Hook notes 'Remind me next time we talk about this'
Confirm-Check ($ref.Contains('save_reminder') -and $ref.Contains('open decision') -and !$ref.Contains('BBQ saved') -and !(Invoke-Tool search_reminders @{query='about this'}).items.Count) 'resolve pronoun instead of storing a placeholder'
$null=Invoke-Hook water '' startup
$opening=Invoke-Hook water 'Plan a bottled water business, distribution and supply chain.'
$snapshot=Get-Offer water $opening
$park=@{session='water';offer=$snapshot.offer;project='Bottled water';text='Plan a bottled water business';context='Include distribution and supply chain. Next step is a concept.'}
$null=Invoke-Tool park_request (@{}+$park+@{extra='bad'}) -expectError
$wrong=$park.Clone();$wrong.session='notes'
$null=Invoke-Tool park_request $wrong -expectError
$parked=Invoke-Tool park_request $park
$null=Invoke-Tool park_request $park -expectError
$same=Get-Offer water $opening
$held=Invoke-Tool get_reminder @{id=$parked.id}
Confirm-Check (!$opening.Contains('bottled water') -and !$opening.Contains('Northwind') -and $held.status -eq 'pending' -and $held.context -ceq $park.context -and $held.project -ceq $park.project -and $held.sourceSession -eq 'water' -and $same.total -eq $snapshot.total -and $same.items.id -notcontains $held.id) 'one project before the choice, outside the original snapshot, no data in hook'
Confirm-Check ($same.items.id -contains $entry.id -and !($same | ConvertTo-Json -Depth 6).Contains('Northwind') -and !$same.items[0].ContainsKey('context')) 'offer omits detailed context, available on selection'
$choice2=Invoke-Hook water '2'
$choice3=Invoke-Hook water '3'
Confirm-Check ($choice2.Contains('2 means explore BBQ, never snooze') -and $choice3.Contains('3 means open_dashboard only') -and (Invoke-Tool get_reminder @{id=$held.id}).status -eq 'pending' -and (Invoke-Tool get_reminder @{id=$entry.id}).revision -eq $enriched.revision) 'discussion and dashboard hints preserve both projects'
$null=Invoke-Hook duplicate '' startup
$dup=Get-Offer duplicate (Invoke-Hook duplicate 'Plan water')
$attempt=$park.Clone();$attempt.session='duplicate';$attempt.offer=$dup.offer
$null=Invoke-Tool park_request $attempt -expectError
$null=Invoke-Hook duplicate 'different turn'
$attempt.text='Too late'
$null=Invoke-Tool park_request $attempt -expectError
Confirm-Check ((Invoke-Tool get_reminder @{id=$held.id}).revision -eq $held.revision) 'duplicate and late parking do not renew topics'
$null=Invoke-Hook changed '' startup
$changed=Get-Offer changed (Invoke-Hook changed 'Develop a new proposal')
$changedPark=Invoke-Tool park_request @{session='changed';offer=$changed.offer;project='Atlas';text='Pilot';context='Trial run'}
$null=Invoke-Tool move_reminder @{id=$changedPark.id;revision=$changedPark.revision;project='Studio'}
$null=Invoke-Tool continue_request @{session='changed';offer=$changed.offer} -expectError
Confirm-Check ((Invoke-Tool get_reminder @{id=$entry.id}).revision -eq $enriched.revision -and (Invoke-Tool get_reminder @{id=$changedPark.id}).status -eq 'pending') 'concurrent change to parked idea rolls back entire choice'
$choice1=Invoke-Hook water '1'
$resume=Invoke-Tool continue_request @{session='water';offer=$snapshot.offer}
$null=Invoke-Tool continue_request @{session='water';offer=$snapshot.offer} -expectError
Confirm-Check ($choice1.Contains('continue_request') -and $resume.resumed -eq $held.id -and (Invoke-Tool get_reminder @{id=$held.id}).status -eq 'used' -and (Invoke-Tool get_reminder @{id=$entry.id}).until -eq $resume.until -and !(Invoke-Tool get_reminder @{id=$changedPark.id}).until) 'resume first request and snooze only original snapshot, once'
$null=Invoke-Hook saveFirst '' startup
$firstSave=Invoke-Hook saveFirst "Let's talk about battery recycling later."
$priorOffer=Get-Offer saveFirst $firstSave
$null=Invoke-Tool park_request @{session='saveFirst';offer=$priorOffer.offer;project='Batteries';text='Extra copy';context='Do not save'} -expectError
$idea=Invoke-Tool save_reminder @{session='saveFirst';project='Batteries';text='Review battery recycling';context='Background materials. Decide a reuse route.'}
$continued=Invoke-Tool continue_request @{session='saveFirst';offer=$priorOffer.offer}
$ideaDetail=Invoke-Tool get_reminder @{id=$idea.id}
Confirm-Check ($firstSave.Contains('save_reminder once') -and !$continued.resumed -and $ideaDetail.status -eq 'pending' -and !$ideaDetail.until -and $ideaDetail.context.Contains('Decide a reuse route')) 'first-turn deferral cannot be parked twice or consumed by continuing'
$test = "$stage\Checks.exe"
$files = @(Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Filter '*.cs' | ForEach-Object FullName)
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /noconfig /nologo /target:exe /main:Checks /platform:x64 /codepage:65001 /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll "/out:$test" $files "$PSScriptRoot\tests\Checks.cs"
if ($LASTEXITCODE -ne 0) {throw 'Checks did not compile.'}
& $test $fixture
if ($LASTEXITCODE -ne 0) {throw 'Queue checks failed.'}
& $test $fixture dashboard
if ($LASTEXITCODE -ne 0) {throw 'Dashboard checks failed.'}
Copy-Item -LiteralPath "$fixture\dashboard-inbox\dashboard-preview.png" -Destination "$stage\dashboard-preview.png"
Copy-Item -LiteralPath "$fixture\dashboard-inbox\projects-preview.png" -Destination "$stage\projects-preview.png"
Copy-Item -LiteralPath "$fixture\dashboard-inbox\master-preview.png" -Destination "$stage\master-preview.png"
Copy-Item -LiteralPath "$fixture\dashboard-inbox\alerts-preview.png" -Destination "$stage\alerts-preview.png"
} finally {
    $dir = Get-Item -LiteralPath $fixture -Force
    if ($dir.Name -match '^bbq-check-[a-f0-9]{32}$' -and $dir.FullName -eq $fixture -and
        $dir.Parent.FullName -eq $tmpRoot.TrimEnd('\') -and !$dir.LinkType -and
        !($dir.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        foreach ($folder in @("$fixture\unit-inbox","$fixture\dashboard-inbox",$fixture)) {
            if (!(Test-Path -LiteralPath $folder)) {continue}
            $item = Get-Item -LiteralPath $folder -Force
            if ($item.LinkType -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {continue}
            foreach ($name in @('inbox.json','inbox.lock','bbq.sqlite3','bbq.sqlite3-journal','dashboard-preview.png','projects-preview.png','alerts-preview.png','master-preview.png')) {
                $file = Join-Path $folder $name
                if (Test-Path -LiteralPath $file -PathType Leaf) {Remove-Item -LiteralPath $file}
            }
            if (!(Get-ChildItem -LiteralPath $folder -Force)) { [IO.Directory]::Delete($folder) }
        }
    }
}
