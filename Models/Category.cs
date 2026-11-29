namespace Whisk_Bliss.Models
{
	public class Category
	{
		public int Id { get; set; }
		public string? Name { get; set; }
		public string? Description { get; set; }
		public int sortOrder { get; set; }
		public bool isActive { get; set; }

		public List<MenuItem> menuitems { get; set; } = [];

		//public string Bhavya { get; set; }
	}
}
