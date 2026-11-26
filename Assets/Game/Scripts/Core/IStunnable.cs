namespace Bramblelume.Core
{
    /// <summary>
    /// Interface for any entity that can be temporarily stunned (e.g. upon taking a Perfect Block).
    /// </summary>
    public interface IStunnable
    {
        void Stun(float duration);
    }
}
