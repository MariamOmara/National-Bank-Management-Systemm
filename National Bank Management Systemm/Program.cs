using Microsoft.EntityFrameworkCore;
using NationalBank;
using NationalBank.Data;
using NationalBank.Models;

Console.OutputEncoding = System.Text.Encoding.UTF8;

using var db = new BankDbContext();

while (true)
{
    Console.Clear();
    Console.WriteLine("========================================");
    Console.WriteLine("    National Bank - Management");
    Console.WriteLine("========================================");
    Console.WriteLine("  1) Add a new Customer");
    Console.WriteLine("  2) Open a new Account for a Customer");
    Console.WriteLine("  3) Update Account Status (Active / Closed)");
    Console.WriteLine("  4) Remove an Account from a Customer");
    Console.WriteLine("  5) List all Customers (with accounts)");
    Console.WriteLine("  0) Exit");
    Console.WriteLine("----------------------------------------");
    Console.Write("  Enter choice: ");

    var choice = Console.ReadLine()?.Trim();
    if (choice == "0") break;

    Console.WriteLine();
    try
    {
        switch (choice)
        {
            case "1": AddCustomer(); break;
            case "2": OpenAccount(); break;
            case "3": UpdateStatus(); break;
            case "4": RemoveAccount(); break;
            case "5": ListCustomers(); break;
            default: Input.Error("Invalid option, please choose from the menu."); break;
        }
    }
    catch (DbUpdateException ex)
    {
        db.ChangeTracker.Clear();
        Input.Error($"Database error: {ex.InnerException?.Message ?? ex.Message}");
    }

    Console.WriteLine();
    Console.WriteLine("Press any key to return to the menu...");
    Console.ReadKey(true);
}

db.Database.CloseConnection();
Console.WriteLine("Goodbye!");


void AddCustomer()
{
    Console.WriteLine("--- Add New Customer ---");
    var name = Input.ReadString("Full Name");
    var nid = Input.ReadString("National ID", s =>
        Input.ValidateNationalId(s) ??
        (db.Customers.Any(c => c.NationalId == s) ? "A customer with this National ID already exists." : null));
    var dob = Input.ReadDate("Date of Birth");
    var email = Input.ReadString("Email", Input.ValidateEmail);
    var phone = Input.ReadString("Phone", Input.ValidatePhone);
    var address = Input.ReadString("Address");
    var type = Input.ReadEnum<CustomerType>("Customer Type");

    var customer = new Customer
    {
        FullName = name,
        NationalId = nid,
        DateOfBirth = dob,
        Email = email,
        PhoneNumber = phone,
        Address = address,
        CustomerType = type
    };
    db.Customers.Add(customer);
    db.SaveChanges();

    Console.WriteLine();
    Input.Success($"Customer created successfully. CustomerId = {customer.Id}");
}

void OpenAccount()
{
    Console.WriteLine("--- Open New Account ---");
    var accNo = Input.ReadString("Account Number");
    var type = Input.ReadEnum<AccountType>("Account Type");
    var branchCode = Input.ReadString("Branch Code").ToUpper();
    var customerId = Input.ReadInt("Customer Id");
    var role = Input.ReadEnum<OwnershipType>("Ownership Role");

    Input.Info($"Validating branch '{branchCode}' and customer #{customerId}...");

    if (!db.Branches.Any(b => b.Code == branchCode)) { Input.Error($"Branch '{branchCode}' does not exist."); return; }
    if (!db.Customers.Any(c => c.Id == customerId)) { Input.Error($"Customer #{customerId} does not exist."); return; }

    var account = db.Accounts.Include(a => a.CustomerAccounts).FirstOrDefault(a => a.AccountNumber == accNo);

    if (account is null)
    {
        if (role != OwnershipType.Primary)
        {
            Input.Error("A new account must be opened with a Primary owner first.");
            return;
        }
        account = new Account
        {
            AccountNumber = accNo,
            AccountType = type,
            BranchCode = branchCode,
            CurrentBalance = 0,
            OpeningDate = DateTime.Today
        };
        db.Accounts.Add(account);
    }
    else
    {
        // add
        if (account.BranchCode != branchCode) { Input.Error("This account belongs to a different branch."); return; }
        if (account.CustomerAccounts.Any(x => x.CustomerId == customerId)) { Input.Error("This customer already owns this account."); return; }
        if (role == OwnershipType.Primary && account.CustomerAccounts.Any(x => x.OwnershipType == OwnershipType.Primary))
        { Input.Error("This account already has a Primary owner."); return; }
    }

    db.CustomerAccounts.Add(new CustomerAccount
    {
        CustomerId = customerId,
        Account = account,
        OwnershipType = role,
        OwnershipStartDate = DateTime.Today,
        AccountStatus = AccountStatus.Active
    });
    db.SaveChanges();

    Input.Success($"Account '{accNo}' created and linked to customer {customerId} as {role} owner.");
}

void UpdateStatus()
{
    Console.WriteLine("--- Update Account Status ---");
    var accNo = Input.ReadString("Account Number");
    var customerId = Input.ReadInt("Customer Id");

    var link = db.CustomerAccounts.FirstOrDefault(x => x.AccountNumber == accNo && x.CustomerId == customerId);
    if (link is null) { Input.Error("No such account/customer link was found."); return; }

    var status = Input.ReadEnum<AccountStatus>("New Status");
    link.AccountStatus = status;
    db.SaveChanges();

    Input.Success($"Status updated to {status}.");
}

void RemoveAccount()
{
    Console.WriteLine("--- Remove Account From Customer ---");
    var accNo = Input.ReadString("Account Number");
    var customerId = Input.ReadInt("Customer Id");

    var link = db.CustomerAccounts.FirstOrDefault(x => x.AccountNumber == accNo && x.CustomerId == customerId);
    if (link is null) { Input.Error("No such account/customer link was found."); return; }

    db.CustomerAccounts.Remove(link);
    db.SaveChanges();

    Console.WriteLine();
    Input.Success("  Ownership link deleted.");

    //  remove 
    if (!db.CustomerAccounts.Any(x => x.AccountNumber == accNo))
    {
        var acc = db.Accounts.Find(accNo);
        if (acc is not null)
        {
            db.Accounts.Remove(acc);
            db.SaveChanges();
            Input.Info($"      That was the last owner - account '{accNo}' was also removed.");
        }
    }
}

void ListCustomers()
{
    Console.WriteLine("--- All Customers ---\n");

    // Eager loading
    var customers = db.Customers
        .Include(c => c.CustomerAccounts)
            .ThenInclude(ca => ca.Account)
                .ThenInclude(a => a.Branch)
        .AsNoTracking()
        .OrderBy(c => c.Id)
        .ToList();

    if (customers.Count == 0) { Console.WriteLine("  (no customers yet)"); return; }

    foreach (var c in customers)
    {
        Console.WriteLine($"  #{c.Id} {c.FullName} ({c.CustomerType})");
        if (c.CustomerAccounts.Count == 0) { Console.WriteLine("      (no accounts)"); continue; }

        foreach (var ca in c.CustomerAccounts)
        {
            var a = ca.Account;
            Console.WriteLine($"      {a.AccountNumber,-10} {a.AccountType,-9} Balance: {a.CurrentBalance,12:N2}   " +
                              $"{ca.OwnershipType,-8} {ca.AccountStatus,-7} @ {a.Branch.Name}");
        }
    }
}