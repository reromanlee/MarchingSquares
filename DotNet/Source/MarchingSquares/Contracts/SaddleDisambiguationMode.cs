namespace Reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Controls how ambiguous Marching Squares saddle cells (cases 5 and 10) resolve connectivity.
    /// </summary>
    public enum SaddleDisambiguationMode
    {
        /// <summary>
        /// Evaluates the bilinear center average against the iso-level (asymptotic decider).
        /// </summary>
        AsymptoticDecider = 0,

        /// <summary>
        /// Always connects diagonally opposite inside corners into a single filled bridge.
        /// </summary>
        ConnectInside = 1,

        /// <summary>
        /// Always separates diagonally opposite inside corners into two disjoint triangles.
        /// </summary>
        SeparateInside = 2
    }
}
