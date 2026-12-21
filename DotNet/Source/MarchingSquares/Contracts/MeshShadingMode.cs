namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Controls vertex sharing and facet indexing during triangle mesh extraction.
    /// </summary>
    public enum MeshShadingMode
    {
        /// <summary>
        /// Shares corner and edge vertices across adjacent cells for minimal vertex count.
        /// </summary>
        IndexedSharedVertices = 0,

        /// <summary>
        /// Emits unique vertices per triangle with deterministic facet identifiers for flat LowPoly shading.
        /// </summary>
        FlatPerTriangle = 1
    }
}
