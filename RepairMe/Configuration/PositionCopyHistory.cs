namespace RepairMe
{
    /// <summary>Copies positions between profiles and undoes the most recent copy into the profile it overwrote.</summary>
    internal sealed class PositionCopyHistory
    {
        private PositionProfile? _undoTarget;
        private readonly PositionProfile _undoPositions = new();

        internal bool CanUndo => _undoTarget != null;

        /// <summary>Returns false, leaving the undo state untouched, when there is nothing to copy.</summary>
        internal bool Copy(PositionProfile? source, PositionProfile target)
        {
            if (source == null || ReferenceEquals(source, target))
                return false;

            _undoPositions.CopyFrom(target);
            _undoTarget = target;
            target.CopyFrom(source);
            return true;
        }

        internal bool Undo()
        {
            if (_undoTarget == null)
                return false;

            _undoTarget.CopyFrom(_undoPositions);
            _undoTarget = null;
            return true;
        }
    }
}
