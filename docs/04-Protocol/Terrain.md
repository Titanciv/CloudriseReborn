# Terrain files

[Protocol index](../PROTOCOL.md) · [Enemies](../03-Systems/Enemies.md)

Read from the client's own loading routines, implemented in `server/HeightMap.cs`. At least 70% of the waypoints near enemies have to fit, otherwise the server ignores the heights of that map.

- `info.block`: u8 kind (1 or 2), i32 tiles in x and y, four floats (two corners, the first is the origin), i32 blocks in x and y, i32 tiles per block in x and y, sizes and a checksum. A tile has 16 × 16 cells of 25 units.
- `<x>_<y>.block`: u16 tiles in x and y, u32 sizes in memory, of images and of marks, images, marks, then the tiles row by row: u32 size, u8 leaves (0 means 256), u32 start of the image (3 bytes per cell, the first is the leaf), per leaf a u16 place in steps of 8 bytes with the top bit for borrowed.
- Floors of a place: borrowed ones are a u32 (12 bits x, 12 bits y of a tile, 8 bits cell), others u8 count, u16 number of its marks, then per floor u8 mask, i16 top, i16 bottom, u8 direction, i8 slope. 0x3C8B ends it.
- Marks follow the images of a block, 16 bytes each: eight u16. Bit n of a floor's mask means the n-th of them. Marks 0 are 1 (ground) and 2 (water). Others name a floor that can be [switched](../03-Systems/Footing.md), such as 1 and 107. The client keeps 1024 such numbers for everybody and as many for each figure. A floor is firm if its number is set for everybody and not set for the figure. Read on 2027-01-02 from the heights of map d64 and the client's test for a floor (14014DE60).
- Heights come in steps of 10, one stands on the top of a floor. A walking actor is put on ground at most 50 above or below its step, a standing one counts as airborne about 10 above it.
