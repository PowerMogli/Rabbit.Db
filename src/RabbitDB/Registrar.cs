// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Registrar.cs" company="">
//   
// </copyright>
// <summary>
//   The registrar.
// </summary>
// --------------------------------------------------------------------------------------------------------------------
namespace RabbitDB
{
    using System;
    using System.Collections.Concurrent;

    /// <summary>
    /// The registrar.
    /// </summary>
    /// <typeparam name="T">
    /// </typeparam>
    public static class Registrar<T>
    {
        #region Static Fields

        /// <summary>
        /// The _container.
        /// </summary>
        private static readonly ConcurrentDictionary<string, T> Container = new ConcurrentDictionary<string, T>();

        #endregion

        #region Public Methods and Operators

        /// <summary>
        /// The flush.
        /// </summary>
        public static void Flush()
        {
            Container.Clear();
        }

        /// <summary>
        /// Registers a value for the given namespace.
        /// </summary>
        /// <param name="nameSpace">
        /// </param>
        /// <param name="value">
        /// </param>
        /// <returns>
        /// The <see cref="bool"/>.
        /// </returns>
        public static bool Register(string nameSpace, T value)
        {
            return !Container.ContainsKey(nameSpace) && Container.TryAdd(nameSpace, value);
        }

        #endregion

        #region Methods

        /// <summary>
        /// The get for.
        /// </summary>
        /// <param name="entityType">
        /// The entity type.
        /// </param>
        /// <returns>
        /// The <see cref="T"/>.
        /// </returns>
        internal static T GetFor(Type entityType)
        {
            // Looks up "A.B.Type.*", "A.B.*", "A.*" and ".*", in that order.
            string nameSpace = entityType.ToString();

            while (true)
            {
                if (Container.TryGetValue(nameSpace + ".*", out T value))
                {
                    return value;
                }

                if (nameSpace.Length == 0)
                {
                    throw new InvalidOperationException(
                        $"No {typeof(T).Name} is registered for {entityType.FullName}. "
                        + $"Call Registrar<{typeof(T).Name}>.Register(\"{entityType.Namespace}.*\", ...) before using it.");
                }

                int lastDot = nameSpace.LastIndexOf('.');
                nameSpace = lastDot < 0 ? string.Empty : nameSpace.Substring(0, lastDot);
            }
        }

        #endregion
    }
}