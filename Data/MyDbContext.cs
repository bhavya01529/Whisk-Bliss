using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Models;

namespace Whisk_Bliss.Data;

public class MyDbContext : IdentityDbContext<Staff>
{
	public MyDbContext(DbContextOptions<MyDbContext> options)
		: base(options)
	{
	}

	public DbSet<Category> Categories => Set<Category>();
	public DbSet<MenuItem> MenuItems => Set<MenuItem>();
	public DbSet<Customer> Customers => Set<Customer>();
	public DbSet<Order> Orders => Set<Order>();
	public DbSet<OrderItem> OrderItems => Set<OrderItem>();
	public DbSet<ProductOption> Products => Set<ProductOption>();
	public DbSet<ProductOptionChoice> ProductOptionChoice => Set<ProductOptionChoice>();


	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);
		builder.Entity<Staff>().ToTable("Staff");
	}
}