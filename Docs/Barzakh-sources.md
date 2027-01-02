# Barzakh station assets

The station reuses the project's metro, train, Moroccan posters, seats, schoolbag, ticket, characters, office and dialogue UI. The platform walls, pillars and service stair walls retain the original PSX tile image, `tile_tile.jpg`. The visual reference for operating it was the handheld viewfinder in [Unholy Pepperoni](https://andriykodev.itch.io/unholy-pepperoni), visible in [this gameplay segment](https://www.youtube.com/watch?v=8f5QIOdcb7M&t=400s). No game files, interface artwork or audio were taken from that title.

## Surface and prop sources

The following assets are offered under CC0 1.0 by [Poly Haven](https://polyhaven.com/license). Imported materials use base colour, OpenGL normals and a linear channel mask for URP Lit. The mask stores metallic in red, occlusion in green and the inverse of roughness in alpha. On nonmetallic surfaces without a separate occlusion map the first two channels are zero and one respectively.

| Local name | Asset | Artist |
| --- | --- | --- |
| Platform | [Worn Tile Floor](https://polyhaven.com/a/worn_tile_floor) | Dimitrios Savva |
| PocketCamera | [Camera 01](https://polyhaven.com/a/Camera_01) | Rajil Jose Macatangay |
| Concrete | [Concrete Wall 007](https://polyhaven.com/a/concrete_wall_007) | Dario Barresi, Rico Cilliers, Charlotte Baglioni |
| Timber | [Wood Table Worn](https://polyhaven.com/a/wood_table_worn) | Dimitrios Savva, Rico Cilliers |
| Drawers | [Vintage Wooden Drawer 01](https://polyhaven.com/a/vintage_wooden_drawer_01) | James Ray Cock |
| Register | [Clipboard](https://polyhaven.com/a/clipboard) | ProgrammerOnCoffee |

The glTF props were exported to FBX with Blender 4.5. The camera uses the original rangefinder body and lens without the loose tabletop strap. Rangefinder and Barrel use the supplied textures, with the occlusion, roughness and metalness channels repacked for Unity. The trim uses the original strap colour map.

## Field recordings

Joseph SARDIN made the following recordings available under [BigSoundBank’s CC0 license](https://bigsoundbank.com/licenses.html). The original OGG recordings are in `Assets/Barzakh/Audio`.

| Local name | Recording |
| --- | --- |
| Concourse | [Paris metro corridor #1](https://bigsoundbank.com/metro-corridor-paris-1-s0093.html) |
| TrainDoor | [Train door beeps](https://bigsoundbank.com/train-door-beeps-s3343.html) |
| Ballast | [Neon light or transformer buzz #1](https://bigsoundbank.com/neon-or-transformer-1-s2118.html) |
| Shore | [Small waves](https://bigsoundbank.com/beach-small-waves-s0265.html) |
| Ticket | [Page turn](https://bigsoundbank.com/turned-page-s0164.html) |
