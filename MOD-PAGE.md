<!--
  The mod-page description. Paste everything below this comment into the listing.

  Written for someone deciding whether to download: short and player-facing, no version history, no internals,
  no emojis. The Forge shows "Tarkov" as "T*****": say "EFT". No raw HTML there. It covers the 4.1 and 5.0 builds.
  The GIFs load from this repo's main branch, so they only show once images/ is pushed.

  Short-description field:
    "Grenades glow until they go off, even through walls: yours at any range, everyone else's when they land near you."
-->

# Grenade Glow

Thrown grenades glow until they go off, and you can see them through walls: your own at any distance, everyone else's when
they come near you. Inspired by Battlefield's grenade indicator.

![A thrown grenade glowing orange](https://raw.githubusercontent.com/JoelHauser/BF-nade-indicator/main/images/orange.gif)

## What it does

- Frag, stun, smoke and gas grenades all glow
- Your own glow at any distance
- Everyone else's glow only within 25 metres of you, so you get a warning without seeing across the map
- The glow shows through walls and cover, so you know where it landed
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

All in the F12 menu. The first two apply from the next throw; the rest change live, even on a grenade in the air:

- **Glowing grenades**: on or off
- **Glow for everyone**: on by default; turn it off to see only your own
- **Range for other grenades**: 5 to 100 metres, 25 by default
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
