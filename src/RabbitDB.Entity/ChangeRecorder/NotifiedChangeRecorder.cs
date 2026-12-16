using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

using RabbitDB.Utils;

namespace RabbitDB.Entity.ChangeRecorder
{
    /// <summary>
    ///     Records changes of an entity that raises PropertyChanged: only properties it announced are checked,
    ///     and only while their value differs from the snapshot (a value set back is no change).
    /// </summary>
    internal class NotifiedChangeRecorder : BaseChangeRecorder
    {
        private readonly INotifyPropertyChanged _entity;

        private readonly HashSet<string> _notified = new HashSet<string>();

        private readonly Dictionary<string, object> _pending = new Dictionary<string, object>();

        private Dictionary<string, object> _snapshot = new Dictionary<string, object>();

        public NotifiedChangeRecorder(INotifyPropertyChanged entity, IValidEntityArgumentsReader validEntityArgumentsReader)
            : base(validEntityArgumentsReader)
        {
            _entity = entity;
            _entity.PropertyChanged += OnPropertyChanged;
        }

        public override void ClearChanges()
        {
            _pending.Clear();
        }

        public override void ComputeSnapshot<TEntity>(TEntity entity)
        {
            _snapshot = ValidArgumentReader.ReadValidEntityArguments().ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        public override KeyValuePair<string, object>[] ComputeValuesToUpdate()
        {
            _pending.Clear();
            foreach (KeyValuePair<string, object> kvp in ValidArgumentReader.ReadValidEntityArguments())
            {
                if (_notified.Contains(kvp.Key) && _snapshot.TryGetValue(kvp.Key, out object original) && !Equals(original, kvp.Value))
                {
                    _pending[kvp.Key] = kvp.Value;
                }
            }

            return _pending.ToArray();
        }

        // The written values become the snapshot: setting the loaded value again afterwards is a change.
        public override void MergeChanges()
        {
            foreach (KeyValuePair<string, object> change in _pending)
            {
                _snapshot[change.Key] = change.Value;
            }

            _pending.Clear();
            _notified.Clear();
        }

        public override void Dispose()
        {
            if (Disposed)
            {
                return;
            }

            _entity.PropertyChanged -= OnPropertyChanged;
            Disposed = true;
        }

        private void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            _notified.Add(e.PropertyName);
        }
    }
}
