using System; // Import the base System namespace for core functions
using System.Collections.Generic; // Import for using the List collection

namespace EcosystemSimulation // Define the container for the project classes
{
    // --- 1. BASE CLASS ---
    public abstract class Animal // Define an abstract base class; cannot be instantiated directly
    {
        public int X { get; set; } // Property to store the horizontal coordinate
        public int Y { get; set; } // Property to store the vertical coordinate
        public bool HasMoved { get; set; } // Flag to prevent an animal from moving twice in one turn
        public int Age { get; protected set; } // Tracks how many steps the animal has lived
        public int Hunger { get; protected set; } // Tracks turns since the last meal

        protected Animal(int x, int y) // Constructor to initialize a new animal at a position
        {
            X = x; // Assign the starting X coordinate
            Y = y; // Assign the starting Y coordinate
            HasMoved = false; // Initialize the move flag to false
            Age = 0; // Set initial age to zero
            Hunger = 0; // Set initial hunger to zero
        }

        public abstract void Move(Animal[,] grid); // Force derived classes to define movement logic
        public abstract Animal Reproduce(Animal[,] grid); // Force derived classes to define birth logic
        public virtual bool ShouldDie() => false; // Default death logic (never dies unless overridden)

        protected bool IsValid(int x, int y, int size) // Helper to check if a coordinate is inside the grid
        {
            return x >= 0 && x < size && y >= 0 && y < size; // Returns true if within bounds
        }
    }

    // --- 2. MOUSE CLASS ---
    public class Mouse : Animal // Mouse inherits from the Animal base class
    {
        public Mouse(int x, int y) : base(x, y) { } // Calls the base Animal constructor

        public override void Move(Animal[,] grid) // Implementation of Mouse movement
        {
            int size = grid.GetLength(0); // Get the width/height of the grid
            int[] dx = { 0, 0, 1, -1 }; // Possible X direction shifts (Up, Down, Right, Left)
            int[] dy = { 1, -1, 0, 0 }; // Possible Y direction shifts (Up, Down, Right, Left)

            (int nextX, int nextY) bestMove = (X, Y); // Variable to store the safest calculated move
            double maxDistToSnake = -1; // Variable to track which move stays furthest from danger

            for (int i = 0; i < 4; i++) // Loop through the 4 possible cardinal directions
            {
                int nx = X + dx[i]; // Calculate potential new X
                int ny = Y + dy[i]; // Calculate potential new Y

                if (IsValid(nx, ny, size) && grid[nx, ny] == null) // If the spot is in bounds and empty
                {
                    double distToNearestSnake = 2.0; // Default "safe" distance value
                    for (int j = 0; j < 4; j++) // Look one step further from the potential spot
                    {
                        int sx = nx + dx[j]; // Neighbor X of the potential spot
                        int sy = ny + dy[j]; // Neighbor Y of the potential spot
                        if (IsValid(sx, sy, size) && grid[sx, sy] is Snake) // If a snake is there
                        {
                            distToNearestSnake = 1.0; // Reduce the safety score
                            break; // Stop looking at other neighbors for this spot
                        }
                    }

                    if (distToNearestSnake > maxDistToSnake) // If this spot is safer than previous options
                    {
                        maxDistToSnake = distToNearestSnake; // Update the highest safety score
                        bestMove = (nx, ny); // Set this as the current best move
                    }
                }
            }

            if (bestMove != (X, Y)) // If a valid move was found
            {
                grid[X, Y] = null; // Clear the old position in the grid
                X = bestMove.nextX; // Update internal X coordinate
                Y = bestMove.nextY; // Update internal Y coordinate
                grid[X, Y] = this; // Place the mouse in the new grid position
            }
            Age++; // Increment age after attempting to move
        }

        public override Animal Reproduce(Animal[,] grid) // Implementation of Mouse reproduction
        {
            if (Age > 0 && Age % 2 == 0) // Every 2 turns, the mouse tries to breed
            {
                int[] dx = { 0, 0, 1, -1 }; // Potential birth directions
                int[] dy = { 1, -1, 0, 0 }; // Potential birth directions
                for (int i = 0; i < 4; i++) // Check neighbors for an empty spot
                {
                    int nx = X + dx[i], ny = Y + dy[i]; // Calculate neighbor coordinates
                    if (IsValid(nx, ny, grid.GetLength(0)) && grid[nx, ny] == null) // If spot is empty
                        return new Mouse(nx, ny); // Create and return a new baby Mouse
                }
            }
            return null; // Return null if no space or not time to reproduce
        }
    }

    // --- 3. SNAKE CLASS ---
    public class Snake : Animal // Snake inherits from the Animal base class
    {
        public Snake(int x, int y) : base(x, y) { } // Calls the base Animal constructor

        public override void Move(Animal[,] grid) // Implementation of Snake movement (hunting)
        {
            int size = grid.GetLength(0); // Determine grid boundaries
            int[] dx = { 0, 0, 1, -1 }; // Directional X offsets
            int[] dy = { 1, -1, 0, 0 }; // Directional Y offsets

            (int nextX, int nextY) target = (X, Y); // Variable to store where the snake will move
            bool foundPrey = false; // Flag to stop searching if a mouse is found

            for (int d = 1; d <= 2 && !foundPrey; d++) // Check distance of 1 and then 2 for prey
            {
                for (int i = 0; i < 4; i++) // Check all 4 directions at current distance
                {
                    int tx = X + (dx[i] * d), ty = Y + (dy[i] * d); // Calculate target search coordinate
                    if (IsValid(tx, ty, size) && grid[tx, ty] is Mouse) // If a mouse is spotted
                    {
                        int moveX = X + dx[i], moveY = Y + dy[i]; // Determine the immediate step toward it
                        if (IsValid(moveX, moveY, size) && !(grid[moveX, moveY] is Snake)) // Don't crash into snakes
                        {
                            target = (moveX, moveY); // Set movement target
                            foundPrey = true; // Mark hunting as successful
                            break; // Exit inner loop
                        }
                    }
                }
            }

            if (!foundPrey) // If no mouse was nearby
            {
                Random r = new Random(); // Initialize random for wandering
                int dir = r.Next(4); // Pick a random direction
                int nx = X + dx[dir], ny = Y + dy[dir]; // Calculate coordinate
                if (IsValid(nx, ny, size) && !(grid[nx, ny] is Snake)) // If spot is valid and not a snake
                    target = (nx, ny); // Set random wander target
            }

            if (target != (X, Y)) // If the snake has a destination
            {
                if (grid[target.nextX, target.nextY] is Mouse) Hunger = 0; // Eat mouse and reset hunger
                else Hunger++; // Increase hunger if moving to empty space

                grid[X, Y] = null; // Remove snake from old spot
                X = target.nextX; // Update internal X
                Y = target.nextY; // Update internal Y
                grid[X, Y] = this; // Place snake in new spot
            }
            else Hunger++; // Increase hunger if snake stayed still

            Age++; // Increment age
        }

        public override Animal Reproduce(Animal[,] grid) // Snake birth logic
        {
            if (Age > 0 && Age % 4 == 0) // Snakes reproduce every 4 turns
            {
                int[] dx = { 0, 0, 1, -1 }; // Neighbor directions
                int[] dy = { 1, -1, 0, 0 }; // Neighbor directions
                for (int i = 0; i < 4; i++) // Look for empty adjacent cell
                {
                    int nx = X + dx[i], ny = Y + dy[i]; // Neighbor coordinates
                    if (IsValid(nx, ny, grid.GetLength(0)) && grid[nx, ny] == null) // If empty
                        return new Snake(nx, ny); // Create baby snake
                }
            }
            return null; // No birth this turn
        }

        public override bool ShouldDie() => Hunger >= 3; // Snakes die if they don't eat for 3 turns
    }












    // --- 4. DAKOTA FULP CLASS (Apex Predator) ---
    public class DakotaFulp : Animal // Inherits from Animal
    {
        public DakotaFulp(int x, int y) : base(x, y) { } // Constructor

        public override void Move(Animal[,] grid) // Movement logic
        {
            int size = grid.GetLength(0); // Get grid size
            int[] dx = { 0, 0, 2, -2 }; // Moves in leaps of 2 units (X)
            int[] dy = { 2, -2, 0, 0 }; // Moves in leaps of 2 units (Y)
            
            Random r = new Random(); // Initialize random
            int dir = r.Next(4); // Pick one of the long-distance jumps
            int nx = X + dx[dir], ny = Y + dy[dir]; // Calculate landing spot

            if (IsValid(nx, ny, size) && (grid[nx, ny] == null || grid[nx, ny] is Mouse || grid[nx, ny] is Snake))
            {
                if (grid[nx, ny] != null) Hunger = 0; // Reset hunger if it lands on (eats) anything
                else Hunger++; // Increase hunger if it lands on empty ground

                grid[X, Y] = null; // Clear old spot
                X = nx; // Update X
                Y = ny; // Update Y
                grid[X, Y] = this; // Place in new spot
            }
            else Hunger++; // Increase hunger if jump was invalid
            Age++; // Increment age
        }

        public override Animal Reproduce(Animal[,] grid) // Reproduction logic
        {
            if (Age > 0 && Age % 6 == 0) // Reproduces slowly (every 6 turns)
            {
                int[] dx = { 0, 0, 1, -1 }; // Adjacent birth spots
                int[] dy = { 1, -1, 0, 0 }; // Adjacent birth spots
                for (int i = 0; i < 4; i++) // Search neighbors
                {
                    int nx = X + dx[i], ny = Y + dy[i]; // Coordinates
                    if (IsValid(nx, ny, grid.GetLength(0)) && grid[nx, ny] == null) // If empty
                        return new DakotaFulp(nx, ny); // Create new DakotaFulp
                }
            }
            return null; // No reproduction
        }

        public override bool ShouldDie() => Hunger >= 5; // Hardier than snakes; dies after 5 turns of hunger
    }

    // --- 5. ECOSYSTEM GRID MANAGER ---
    public class EcosystemGrid
    {
        private Animal[,] grid = new Animal[10, 10]; // 10x10 2D array to hold animals
        private Random rand = new Random(); // Random number generator for setup

        public EcosystemGrid() // Constructor
        {
            Populate(40, typeof(Mouse)); // Start with 40 mice
            Populate(10, typeof(Snake)); // Start with 10 snakes
            Populate(5, typeof(DakotaFulp)); // Start with 5 Dakota Fulps
        }

        private void Populate(int count, Type type) // Logic to fill grid randomly
        {
            for (int i = 0; i < count; i++) // Repeat for requested amount
            {
                int x, y; // Coordinate variables
                do { x = rand.Next(10); y = rand.Next(10); } while (grid[x, y] != null); // Find an empty spot
                grid[x, y] = (Animal)Activator.CreateInstance(type, x, y); // Create animal via Reflection
            }
        }

        public void Step() // Main simulation logic for one turn
        {
            List<Animal> currentAnimals = new List<Animal>(); // Temporary list of animals to process
            foreach (var a in grid) if (a != null) { a.HasMoved = false; currentAnimals.Add(a); } // Reset flags and gather list

            foreach (var a in currentAnimals) // Process each animal gathered
            {
                if (grid[a.X, a.Y] != a || a.HasMoved) continue; // Skip if it died this turn or already moved

                a.Move(grid); // Tell animal to move
                a.HasMoved = true; // Mark as moved

                Animal baby = a.Reproduce(grid); // Check for new offspring
                if (baby != null) grid[baby.X, baby.Y] = baby; // Place baby in grid if born

                if (a.ShouldDie()) grid[a.X, a.Y] = null; // Remove animal from grid if it starved
            }
        }

        public void Display() // Visual representation logic
        {
            Console.WriteLine("Ecosystem Simulation (M:Mouse, S:Snake, D:Dakota Fulp)"); // Header info
            Console.WriteLine("------------------------------------------------------"); // Divider
            for (int y = 0; y < 10; y++) // Loop rows
            {
                for (int x = 0; x < 10; x++) // Loop columns
                {
                    char symbol = grid[x, y] switch // Assign character based on object type
                    {
                        Mouse => 'M', // 'M' for Mouse
                        Snake => 'S', // 'S' for Snake
                        DakotaFulp => 'D', // 'D' for DakotaFulp
                        _ => '.' // '.' for empty space
                    };
                    Console.Write(symbol + " "); // Print symbol and a space
                }
                Console.WriteLine(); // New line after each row
            }
        }
    }

    // --- 6. MAIN PROGRAM ENTRY ---
    class Program
    {
        static void Main() // The starting point of the application
        {
            EcosystemGrid sim = new EcosystemGrid(); // Instantiate the grid manager
            while (true) // Continuous loop
            {
                Console.Clear(); // Refresh the console screen
                sim.Display(); // Draw the current state of the grid
                Console.WriteLine("\n[Press any key for the next step | 'Q' to quit]"); // UI instructions
                
                if (Console.ReadKey(true).Key == ConsoleKey.Q) break; // Exit loop if 'Q' is pressed
                
                sim.Step(); // Execute one simulation turn
            }
        }
    }
}