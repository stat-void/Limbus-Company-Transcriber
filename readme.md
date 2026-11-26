NOTE - CURRENTLY A WORK IN PROGRESS. I'm around 90% done with the first "official" release, but it's functional enough that someone could find use out of it already. There are a few things I still need to fix:
* Slightly rework the json text scanning process for very specific edge cases. A lot of Story related files have object with duplicate id values that will currently cause an exception, so I've excluded them until I figure out how to approach them.
* Add a function to log history changes locally, so it's easier to keep track of everything that has changed after stuff has been merged

TODO to self - write the long-term goal ideas once version 1 is properly operational

Everything below is a bunch of rambling on what I thought about writing as the text for this.

What is this?

Have you ever had an issue where you're going through all the json files that Project Moon has made for text editing, then the game gets updated and you have to spend a bunch of time figuring out what got updated and adding them to your custom language? No? Well I do!

At this point, the game has over 2000 text files that's on the rise, with hundreds of thousands if not millions of lines that would need to be manually verified by translators. The goal of this project is to be able to keep track of everything

In its current state, this project exists as a way to locally store a history of all text files. When an update comes out, it can point out if: 
* Completely new text files got added (Will not read the contents in this case)
* An existing file has gotten new rows added to it
* An existing variable has had it's data edited
* Just in case, a variable or a file has been removed

It should be noted that on both Windows and Linux (I'm also assuming Android) all the json text files have line breaks encoded in Windows style (CRLF), so if this copies files over or you theoretically copy files into a custom translation, CRLF is preserved. It is really important that you don't change this, otherwise a lot of the byte calculations WILL start failing because of this line break taking 2 bytes instead of 1.

Please don't expect me to update this super fast and frequently though, since I'm spending more of my coding time making my own game and already let this consume too much from that. If this project gets notable attention from people who find use out of it, I might slightly speed up adding some of the other feature ideas that I've had.

The main reason I started to make this was because I've been making my own altered 'English' that tries to simplify or better explain all the skills, status effects or passives in the game, and there are tens of thousands of lines to go through just for this. I'll probably release that as a separate Github project at some point.

If you want to run this in Godot directly, do note that I'm using .NET code in this. There are several things that you should pay attention to.
* In Godot, make sure to go to 'Project -> Tools -> C# -> Create C# Solution'
* I've set the target framework to .net10, if you start the app and it fails for this, it will also give you a link where you can get the latest version of the SDK
* Also, if you don't want the SDK installer to do any telemetry, you should run a Command Prompt and send the following opt out command to save a custom variable -> 'setx DOTNET_CLI_TELEMETRY_OPTOUT 1'



