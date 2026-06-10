/// <summary>
/// Interface for all game systems - Ensures consistent initialization, updates, and shutdown
/// </summary>
public interface IGameSystem
{
    /// <summary>
    /// Called when the system is first initialized
    /// </summary>
    void Initialize();

    /// <summary>
    /// Called every frame to update the system
    /// </summary>
    /// <param name="deltaTime">Time elapsed since last frame</param>
    void UpdateSystem(float deltaTime);

    /// <summary>
    /// Called when the system should shut down
    /// </summary>
    void Shutdown();

    /// <summary>
    /// Get the name of this system
    /// </summary>
    string GetSystemName();
}
