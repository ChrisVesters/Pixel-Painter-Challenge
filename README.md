# Pixel Painter Challenge

A 2D puzzle game made with Unity 6000.7.0f1. Paint the grid to match a pixel art image, using a limited number of strokes. A stroke is a closed shape, and every cell on or inside it gets the selected color.

To play, open the project in Unity, open `Assets/Scenes/Level.unity` and press Play. What is planned next is in [ROADMAP.md](ROADMAP.md).

## Adding a level

Levels are made from small PNG images, in which every pixel becomes one cell.

### 1. Draw the image

- The width and height are each 2 to 32 pixels, and do not have to be equal.
- Use at most 8 colors. Turn off anti-aliasing (soft edges) in your drawing program, because it adds extra colors.
- Transparent pixels become white. White cells are correct from the start, so they only need painting if a stroke covers them.
- Name the file like the level, starting with its number: `11 Cat.png`. Levels are played in the order of their names, and players see the name, including the number.

Not every image can be painted. The smallest stroke is a triangle of 3 cells, so thinner details are only possible by painting around them. The import rejects some impossible images, such as a checkerboard, but not all of them. Only winning the level proves that it can be done.

### 2. Import it

1. In the Unity menu, choose **Pixel Painter > Levels**.
2. Click **Import image...** and select the PNG.

This creates the level in `Assets/Resources/Levels/`. The image itself is not needed anymore.

### 3. Record a solution

1. Click **Play** next to the new level. It allows 50 moves until it has a solution.
2. Win it in as few strokes as you can.
3. Click **Save as solution** in the Levels window, before restarting or going to the next level.

The first solution sets the move limit to the number of strokes you used plus one. To make the level easier or harder, change **Moves** in the Levels window. It can't be lower than the number of strokes in the solution. Saving a better solution later does not change the limit.

### 4. Run the tests

Choose **Window > General > Test Runner** and run the **EditMode** tests. They replay the solution of every level, and fail for a level without one.

### Changing or removing a level

Importing does not overwrite an existing level. To change the picture, delete the level's `.json` file in Unity's Project window and import the new image. To change the order, rename the `.json` files there.
