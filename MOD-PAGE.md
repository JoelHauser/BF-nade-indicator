<!--
  The mod-page description. Paste everything below this comment into the listing.

  Written for someone deciding whether to download: short and player-facing, no version history, no internals,
  no emojis. The Forge shows "Tarkov" as "T*****": say "EFT". No raw HTML there. It covers the 4.1 and 5.0 builds.
  The GIFs load from this repo's main branch, so they only show once images/ is pushed.

  Short-description field:
    "Your grenades glow until they go off, even through walls. Pick a colour, or go full RGB."
-->

# Grenade Glow

Your grenades glow from the moment they leave your hand until they go off, and you can see them through walls. Inspired by
Battlefield's grenade indicator.

![A thrown grenade glowing orange](https://raw.githubusercontent.com/JoelHauser/BF-nade-indicator/main/images/orange.gif)

## What it does

- Every grenade you throw glows: frag, stun, smoke and gas
- The glow shows through walls and cover, so you always know where it landed
- It stops when the grenade explodes or the smoke starts
- It fades in just after the throw, once the grenade is clear of your face
- Far-off grenades keep a visible glow instead of shrinking to nothing

## RGB mode

Runs through every colour, about once a second, until it goes off.

![A thrown grenade cycling through colours](https://raw.githubusercontent.com/JoelHauser/BF-nade-indicator/main/images/rgb.gif)

## No illumination

Prefer to keep the room dark? Turn Illumination off: the grenade still glows, but casts no light around it.

![A thrown grenade glowing without lighting the hallway](https://raw.githubusercontent.com/JoelHauser/BF-nade-indicator/main/images/no-illumination.gif)

## Settings

All in the F12 menu, and all but the first two change live, even on a grenade in the air:

- **Glowing grenades**: on or off
- **Whose grenades glow**: only yours (default), or everyone's, which shows enemy grenades too
- **See through walls**: on by default
- **Indicator colour**: orange, red, yellow, green, cyan, blue, purple, pink, white, or your own custom colour
- **RGB mode**: off by default
- **Brightness** and **Halo size**
- **Illumination**: on by default

## What it doesn't do

It is purely visual. Fuses, damage and throws are untouched, bots don't react to the glow, and nothing is saved to your
profile: remove it any time.

## Install

Unzip over your SPT folder. Client only, no server part.

To uninstall, delete `GrenadeGlow.dll` from `BepInEx/plugins`.

## Good to know

- Tripwires and grenade-launcher rounds don't glow.
- Fika: not tested yet.
