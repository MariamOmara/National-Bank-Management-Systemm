using Microsoft.EntityFrameworkCore;
using NationalBank.Models;
using System.Reflection.Emit;

namespace NationalBank.Data;

public class BankDbContext : DbContext
{
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Manager> Managers => Set<Manager>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(
            "Server=(localdb)\\MSSQLLocalDB;Database=NationalBankDb;Trusted_Connection=True;TrustServerCertificate=True");

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Manager>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
            e.Property(x => x.HireDate).HasColumnType("date");
        });

        mb.Entity<Branch>(e =>
        {
            e.HasKey(x => x.Code);
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Address).HasMaxLength(250).IsRequired();
            e.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();

            e.HasOne(b => b.Manager)
             .WithOne(m => m.Branch)
             .HasForeignKey<Branch>(b => b.ManagerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Customer>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            e.Property(x => x.NationalId).HasMaxLength(14).IsRequired();
            e.HasIndex(x => x.NationalId).IsUnique();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
            e.Property(x => x.Address).HasMaxLength(250).IsRequired();
            e.Property(x => x.DateOfBirth).HasColumnType("date");
            e.Property(x => x.CustomerType).HasConversion<string>().HasMaxLength(20);
        });

        mb.Entity<Account>(e =>
        {
            e.HasKey(x => x.AccountNumber);
            e.Property(x => x.AccountNumber).HasMaxLength(30);
            e.Property(x => x.CurrentBalance).HasColumnType("decimal(18,2)");
            e.Property(x => x.AccountType).HasConversion<string>().HasMaxLength(20);

            e.HasOne(a => a.Branch)
             .WithMany(b => b.Accounts)
             .HasForeignKey(a => a.BranchCode)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<CustomerAccount>(e =>
        {
            e.HasKey(x => new { x.CustomerId, x.AccountNumber });
            e.Property(x => x.OwnershipType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.AccountStatus).HasConversion<string>().HasMaxLength(20);

            e.HasOne(ca => ca.Customer)
             .WithMany(c => c.CustomerAccounts)
             .HasForeignKey(ca => ca.CustomerId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ca => ca.Account)
             .WithMany(a => a.CustomerAccounts)
             .HasForeignKey(ca => ca.AccountNumber)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Transaction>(e =>
        {
            e.HasKey(x => x.TransactionNumber);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Note).HasMaxLength(300);
            e.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(20);

            e.HasOne(t => t.Account)
             .WithMany(a => a.Transactions)
             .HasForeignKey(t => t.AccountNumber)
             .OnDelete(DeleteBehavior.Cascade);
        });


        mb.Entity<Manager>().HasData(
            new Manager { Id = 1, FullName = "Khaled Mansour", Email = "khaled.mansour@nationalbank.com", PhoneNumber = "01001234567", HireDate = new DateTime(2015, 3, 1) },
            new Manager { Id = 2, FullName = "Sara Hassan", Email = "sara.hassan@nationalbank.com", PhoneNumber = "01207654321", HireDate = new DateTime(2018, 9, 15) },
            new Manager { Id = 3, FullName = "Omar Fathy", Email = "omar.fathy@nationalbank.com", PhoneNumber = "01512345678", HireDate = new DateTime(2020, 1, 10) });

        mb.Entity<Branch>().HasData(
            new Branch { Code = "CAI-01", Name = "Cairo Main Branch", Address = "1 Tahrir Square, Cairo", PhoneNumber = "0225750001", ManagerId = 1 },
            new Branch { Code = "ALX-01", Name = "Alexandria Branch", Address = "10 Corniche Road, Alexandria", PhoneNumber = "034840002", ManagerId = 2 },
            new Branch { Code = "GIZ-01", Name = "Giza Branch", Address = "5 Pyramids Street, Giza", PhoneNumber = "0233850003", ManagerId = 3 });
    }
}