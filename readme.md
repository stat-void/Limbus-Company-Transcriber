# Limbus Company Transcriber

This application is used to simplify the process of writing Custom Languages in Limbus Company. There are thousands of files, and at least 50+ of them get constantly updated by Project Moon. More files are also added as more content gets made, which makes it hard to keep track of every bit of text.

As of right now, this can be used as a local history tracker, storing logs of all the changes done with updates and allow directly writing them into an existing Custom Language as well. If I ever get free time to work more on this, I have ideas on expanding this into a complete language writer, but that will require matching ID's across multiple files to reconstruct views the same way they're shown in the game.

## Installation
The latest build can be downloaded under [Releases](https://github.com/stat-void/Limbus-Company-Transcriber/releases).

However, if you are a power user who wants to run the code directly:
* Visit [Godot Engine](https://godotengine.org) and download the latest .NET version of the engine
* After opening the project in Godot, make sure to go to 'Project -> Tools -> C# -> Create C# Solution'
* The target framework for this has been set to .net10, it will likely fail because of this missing when running for the first time. The failure notification will give a link where you can download the installer for it.
  * If you don't want this installer to do any telemetry, you should run a Command Prompt and send the following opt out command to save a custom variable -> 'setx DOTNET_CLI_TELEMETRY_OPTOUT 1'

## Usage
When you first start the application, it will request for you to select where the game files are located at. Follow the instructions to save its location, after which you open the main menu:

<img src="Assets/ReadMeExtras/Example.png" width="800">

1. Game Language - The game has 3 default languages, English, Japanese and Korean. This option can select which language you want to use as the basis for the Custom Language. All of these are locally stored separately.
2. Scan Button - Picks the locale chosen in '1.' and scans all text files in that folder, comparing against all the text that this app has locally saved to see what files have been added, removed or modified.
3. Custom Language - An editable text box where you can write the name of the files that you want to edit
4. Check Button - Check if a Custom Language folder with the name of '3.' exists. If yes, this name is locally stored and automatically recovered on restart. This is needed for '13.' to function
5. Create Button - If a Custom Language with the given name does not exist, this button automatically generates it for you in the game folder, using the default fonts that Limbus Company also uses. If it exists, then this essentially functions the same as the Check Button.
6. File changes Tab - Up to 3 different tabs shown from the comparison results of '2.' are shown here, whether new files were added, removed, or modified. The number next the names is affected by the buttons from '7.' to '12.', choosing which files you want to write into your Custom Language. Files that are not selected are shown with a darker text, so you can more easily differentiate what changes you want to accept. If no changes were found, a special tab for it is shown instead.
7. Passives Button - Passives in Limbus Company are the separate button that you can click on both Player and Enemy character data, the conditions stored of each character regardless of the Skills they use.
8. Skills Button - Every Attack/Defense/E.G.O that Player Identities and Enemies use during combat.
9. Keywords and Buffs Button - 'Keywords' are all the status effects that you can click on within menus to read what they do. 'Buffs' are nearly identical to Keywords, but are shown in the Combat View below the character. This *might* also copy the actual named keywords of every character, like if they belong to a Corporation, they're a Fixer, belong to a Syndicate etc. 
10. MD E.G.O Gift Button - All the items you can get in Mirror Dungeons and some Story Nodes.
11. MD Event Button - All the events of Mirror Dungeons. You could use this to rewrite the buttons during exploration events, so if something says 'Select to gain a Poise E.G.O Gift', you can rewrite it to what Gift you would actually get.
12. Story and Misc Button - Everything else that isn't covered by the above choices. Misc stuff includes all UI texts that you read outside of the main game loop, like special login events, all the menus you navigate etc.
13. Write to Custom Language Button - Once you've selected which file changes you want to put into your Custom Language, this button will start the write. It's important to note that this write *is destructive*, so if you already have an ID that you edited before, it will get written over. There isn't really a better way to ensure that up to date data is put in, but if there are any requests, I could check if I could add an extra checkmark to not write over existing values.
14. Store to Local Memory Button - Once you're satisfied with all the changes you've made for the Custom Language, this button will store all current changes into local memory, and a log file is added to this applications location of all the changes you could see within the tabs.

## Tidbits
* It should be noted that on both Windows and Linux (I'm also assuming Android) all the json text files have line breaks encoded in Windows style (CRLF), so if this copies files over or you theoretically copy files into a custom translation, CRLF is preserved. It is really important that you don't change this, otherwise a lot of the byte calculations WILL start failing because of this line break taking 2 bytes instead of 1.

* Please don't expect me to update this super fast and frequently, since I'm spending more of my coding time making my own game and already let this project consume too much time from that. If this project gets notable attention from people who find use out of it, I might slightly speed up adding some of the other feature ideas that I've had.

* The main reason I started to make this was because I've been making my own altered 'English' that tries to simplify or better explain all the skills, status effects or passives in the game, and there are tens of thousands of lines to go through just for this. I started having difficulties keeping track on what stuff Project Moon is writing over. I don't know if or when I would make this public either, but again, if there are people who are interested, I can do it.

## Future Plans
If I ever get more time to work on this, here are some of the ideas that I have:

* Optimize the UI visualization for new files - This is the only thing right now that is causing 'lag', so I need to see if I can make a RecyclerView style thing in Godot.
* Build a direct Custom Language editor inside this application. This will not be just a line where you can write text, but instead making accurately sized boxes and font sizes for all the locations that have text, so you can immediately see what the text will end up looking like when you load up the game. This will have to be done in phases due to how many boxes exists everywhere.
* Make this more visually appealing so it doesn't use default Godot logos?
* Release the edited Language that I have. No idea when, but if I do it, I'll link it somewhere in this readme.
