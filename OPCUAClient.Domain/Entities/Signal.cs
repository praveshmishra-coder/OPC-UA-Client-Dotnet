using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OPCUAClient.Domain.Entities
{
    public class Signal
    {
        /// <summary>
        /// Signal name (e.g., "Temperature", "Pressure").
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Current value of the signal.
        /// </summary>
        public object? Value { get; private set; }

        /// <summary>
        /// Timestamp of the last value update.
        /// </summary>
        public DateTime LastUpdated { get; private set; }

        /// <summary>
        /// Indicates if the signal has been successfully read at least once.
        /// </summary>
        public bool HasValue { get; private set; }

        public Signal(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Signal name cannot be null or empty.", nameof(name));

            Name = name;
            HasValue = false;
            LastUpdated = DateTime.MinValue;
        }

        /// <summary>
        /// Updates the signal value and timestamp.
        /// </summary>
        public void UpdateValue(object? value, DateTime timestamp)
        {
            Value = value;
            LastUpdated = timestamp;
            HasValue = true;
        }

        /// <summary>
        /// Returns a formatted string representation of the signal value.
        /// </summary>
        public string GetFormattedValue()
        {
            if (!HasValue || Value == null)
                return "N/A";

            return Value switch
            {
                double d => d.ToString("F2"),
                float f => f.ToString("F2"),
                _ => Value.ToString() ?? "N/A"
            };
        }
    }
}
