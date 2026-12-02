using Microsoft.EntityFrameworkCore;
using Whisk_Bliss.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Whisk_Bliss.Data;

public class MyDbContext : IdentityDbContext<Staff, IdentityRole, string>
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
	public DbSet<CustomerOtpChallenge> CustomerOtpChallenges => Set<CustomerOtpChallenge>();


	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);

		builder.Entity<Staff>().ToTable("Staff");

		builder.Entity<CustomerOtpChallenge>()
			.Property(challenge => challenge.Purpose)
			.HasMaxLength(30)
			.IsRequired();

		builder.Entity<CustomerOtpChallenge>()
			.HasOne(challenge => challenge.Customers)
			.WithMany()
			.HasForeignKey(challenge => challenge.CustomerId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
