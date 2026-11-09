namespace BL_E_Order_Auto.Entities
{
    /// <summary>
    /// Represents a system role for access control.
    /// </summary>
    public class Role
    {
        /// <summary>
        /// Gets or sets the unique identifier for the role.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the unique name of the role (e.g., "Admin", "Customer").
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the collection of users assigned to this role.
        /// </summary>
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
