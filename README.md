# EQL Spellbook

![Downloads](https://img.shields.io/github/downloads/eightbawl/eql-spellbook/total)

Builds spell sets, macros and hotbar buttons for EverQuest Legends, using the spells in your own spellbook. It also has a damage meter that sits on top of your game.

## [Click here to download EQL Spellbook](https://github.com/eightbawl/eql-spellbook/releases/latest/download/EQL.Spellbook.exe)

There's nothing to install. Put it on your Desktop and open it. To see what's new, look at the [release notes](https://github.com/eightbawl/eql-spellbook/releases/latest).

**New here?** [Read the first-time setup guide](EQL%20Spellbook%20first-time%20setup.pdf)

![Battle, Buff, Perm and Pet spell sets for one loadout](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/main.png?v=97)

## What it does

- Builds Battle, Buff, Perm and Pet sets for your classes and level

- [![Watch the walkthrough](video.png)](https://youtu.be/6TKxM9RAAIA)
- Saves them to your loadouts, with macros and hotbar buttons
- Shows your damage per second while you fight
- Tells you out loud when a spell lands, is resisted or fades
- Moves up to better spells as you level
- Learns which of your buffs replace each other
- Lets you change any button on your hotbars, one loadout at a time
- Makes a backup before every save, and you can undo the last one
- Shares sets with friends through a code you can paste in Discord
- Tells you when there's a new version

## Damage meter

A small window that stays on top of your game. It shows you and your pets, and your group if you want. Nobody else is ever listed. Click a row to see what did the damage.

![Damage meter during a group fight](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/meter.png?v=86)

It can also show your XP, motes and fragments per hour, with your best zones for the level you're at. Shrink it to a mini that only shows your damage per second.

You can look back at past fights and copy one for Discord.

![Past fights, with what did the damage and who it hit](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/past-fights.png?v=86)

## Triggers

Click the speaker on any spell in your Battle or Buff set and pick what you want to hear: when it lands, when it's resisted, when it's about to fade, or when it's gone. The words show on the damage meter too.

It works with the voices that come with Windows, or you can get a natural voice that sounds like a person. You can change what it says, and fix any name it says wrong.

Triggers only go by the game's log, and nothing is on until you turn it on.

## One click keeps it up to date

SYNC is a button the program puts on your hotbar. One click in the game tells the program which loadout you're on, your classes and level, your spells, your group and your exaltations.

![Set Up SYNC page](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/sync.png?v=86)

## You choose what goes in each gem

![Picking the kind of spell for each gem](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/spell-types.png?v=86)

## It knows what you already have

Tell it which exaltations you own, or let SYNC find them, and you won't be given a spell you don't need.

![List of exaltations to pick from](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/exaltations.png?v=86)

## Bard song sets

Pick the type of song you want in each gem, or pick the exact songs yourself. Make as many song sets as you want, and swap them in the game with a button.

![Songs by Gem page with two song sets filled in](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/songs.png?v=103)

![Picking the kind of song for gems 9 to 14](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/song-types.png?v=103)

## Change your hotbars

Move, trade or delete any button on a loadout: items, abilities, spells and macros. Right-click an ability to give it a name, or a macro to change its color. To change what a macro does, click it, then click **Edit Macro**.

![Hotbar editor showing item and spell pictures](https://raw.githubusercontent.com/eightbawl/eql-spellbook/main/hotbars.png?v=86)

## Getting started

The [first-time setup guide](EQL%20Spellbook%20first-time%20setup.pdf) has every step with pictures. The short version:

1. In the game, type these in your chat window:

```
/log on
```

```
/outputfile spellbook
```

```
/outputfile inventory
```

2. Close the game completely.
3. [Click here to download EQL Spellbook](https://github.com/eightbawl/eql-spellbook/releases/latest/download/EQL.Spellbook.exe), then open it and go through setup. It puts your buttons on Hotbar 1, page 10, on every loadout.
4. Log in and click **SYNC** on every loadout.

Windows may say it doesn't recognize the program, because it isn't signed. Click **More info**, then **Run anyway**.

## Source code

EQL Spellbook is written in C# with Windows Forms, for the .NET Framework 4 that comes with Windows. I designed and tested it, and the code was written with Claude, an AI.

The code is in the [EQL Spellbook source](EQL%20Spellbook%20source) folder, so you can see exactly what the program does:

- It reads your log, your /outputfile exports, your character's settings files, and the spell data and icons in your game folder
- It only writes to your character's settings files, when you save or say yes to a change, and it makes a backup first
- It never reads the game's memory, changes the game itself, or sends key presses
- It goes online to check GitHub for a new version
- It downloads the natural voice from GitHub only if you click Get, and the voice runs on your computer
- It sends feedback only when you fill out the feedback window and click Send

Free for personal, noncommercial use. You can change it and share it, but you can't sell it. See [LICENSE.md](LICENSE.md).

Streamers and video makers: use it on stream and in your videos all you want, even if you earn money from them.

The natural voice is Kokoro, by hexgrad. See [Voice credits](EQL%20Spellbook%20source/Voice%20credits.txt).

Found a bug, have an idea or need help? [Send me feedback](https://docs.google.com/forms/d/e/1FAIpQLSdw8tbn6dmC6XZiBgOK5vjZH5ibTXFFgDaBEY5qeyEgQ2sP7Q/viewform). You don't need to sign in. If you use GitHub, you can open an issue instead.

This is a fan-made tool. It isn't made or endorsed by the makers of EverQuest Legends.
