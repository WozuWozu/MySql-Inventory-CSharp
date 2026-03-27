using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace MySqlInventory
{
    //Abstract Data type and encapsulation
    public class InventoryItem
    {
        public int ItemID { get; set; }
        public string ItemName { get; set; }
        public int ItemQuantity { get; set; }
        public decimal ItemPrice { get; set; }
        public string ExpiryDate { get; set; }


        public void DisplayInfo()
        {
            Console.WriteLine($"Item: {ItemID} | {ItemName} | Qty: {ItemQuantity} | Price: {ItemPrice} | Expires: {ExpiryDate} ");
        }
    }

    internal class Program
    {
        static string constring = "SERVER=localhost;DATABASE=inventory_system;UID=root;PASSWORD=;";
        // added 3/19/2026 public delagate or parameter  placeholder
        //parameter passing or placeholders
        public delegate void ActionHandler(string message);
        //Define the event itself 
        public static event ActionHandler OnActionComplete;
        static void Main(string[] args)
        {
            // subscribe or link event to subprogram
            OnActionComplete += DisplayNotification;
            CreateTable(); // Creates table on run if it does not exist


            bool running = true;
            while (running)
            {
                Console.WriteLine("\n Inventory Management System: ");
                Console.WriteLine("1. View Inventory");
                Console.WriteLine("2. Add New Item");
                Console.WriteLine("3. Update Item Price");
                Console.WriteLine("4. Delete Item");
                Console.WriteLine("5. View Inventory Summary (Totals/Spoiled)");
                Console.WriteLine("6. Exit Program");

                Console.Write("Select an Option: ");
                string userChoice = Console.ReadLine();

                switch (userChoice)
                {
                    case "1": SearchItems(); break;
                    case "2": PromptAddRecord(); break;
                    case "3": PromptEditPrice(); break;
                    case "4": PromptDeleteRecord(); break;
                    case "5": CalcTotal(); break;
                    case "6": running = false; break;
                    default: Console.WriteLine("Invalid option."); break;
                }
            }
        }

        static void DisplayNotification(string msg)
        {
            Console.WriteLine($"[Notification]: {msg}");
        }

        // if the table wasn't already made heres the method
        static void CreateTable()
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                // no id since theres autoincrement already applied
                string query = @"CREATE TABLE IF NOT EXISTS store_inventory (
                            ItemID INT AUTO_INCREMENT PRIMARY KEY,
                            ItemName VARCHAR(100),
                            ItemQuantity INT,
                            ItemPrice DECIMAL(10,2),
                            ExpiryDate DATE
                        );";

                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
            // Event trigger for user notification
            OnActionComplete?.Invoke("Table 'store_inventory' has been verified or created.");
        }

        static void CreateRecord(string name, int qty, decimal price, string expiry)
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                string query = "INSERT INTO store_inventory (ItemName, ItemQuantity, ItemPrice, ExpiryDate) " +
                               "VALUES (@name, @qty, @price, @expiry)";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@qty", qty);
                    cmd.Parameters.AddWithValue("@price", price);
                    cmd.Parameters.AddWithValue("@expiry", expiry);
                    cmd.ExecuteNonQuery();
                }
            }
            OnActionComplete?.Invoke($"Item {name} added. Database assigned the ID automatically"); // added 3/19/2026 updated for the records additions
        }

        static void SearchItems()
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                string query = "SELECT * FROM store_inventory";
                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        //Object InventoryItem
                        InventoryItem item = new InventoryItem()
                        {
                            ItemID = Convert.ToInt32(reader["ItemId"]),
                            ItemName = reader["ItemName"].ToString(),
                            ItemQuantity = Convert.ToInt32(reader["ItemQuantity"]),
                            ItemPrice = Convert.ToDecimal(reader["ItemPrice"]),
                            ExpiryDate = reader["ExpiryDate"].ToString(),
                        };
                        item.DisplayInfo();
                    }
                }
            }
        }

        //Edit (Update Data)
        static void EditItemPrice(int id, decimal newPrice)
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                string query = "UPDATE store_inventory SET ItemPrice = @price WHERE ItemID = @id";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@price", newPrice);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        //Delete (Remove Data)
        static void DeleteRecord(int id)
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                string query = "DELETE FROM store_inventory WHERE ItemID = @id";
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
            OnActionComplete.Invoke($"Item ID: {id} removed from table");
        }
        static void ListTables()
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                string query = "SHOW TABLES";

                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    Console.WriteLine("--- Tables in Database ---");
                    while (reader.Read())
                    {
                        // The first column contains the table name
                        Console.WriteLine($"- {reader[0]}");
                    }
                }
            }
            OnActionComplete?.Invoke("Database table list retrieved successfully.");
        }

        static void CalcTotal() // method for total inventory
        {
            using (var conn = new MySqlConnection(constring))
            {
                conn.Open();
                // use sum with case for count
                // spoilage
                // item threshold for restock: Quantity < 30

                string query = @"
                    SELECT
                        SUM(ItemQuantity) As TotalQty,
                        SUM(CASE WHEN ExpiryDate < CURDATE() THEN ItemQuantity ELSE 0 END) AS SpoilageQty,
                        COUNT(CASE WHEN ItemQuantity < 30 THEN 1 END) AS ItemsToRestock
                    FROM store_inventory";

                using (var cmd = new MySqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // handles any potential nulls
                        var total = reader["TotalQty"] != DBNull.Value ? reader["TotalQty"] : 0;
                        var spoilage = reader["SpoilageQty"] != DBNull.Value ? reader["SpoilageQty"] : 0;
                        var restockCount = reader["ItemsToRestock"] != DBNull.Value ? reader["ItemsToRestock"] : 0;

                        Console.WriteLine("\n--- Inventory Summary ---");
                        Console.WriteLine($"Total Units in Stock: {total}");
                        Console.WriteLine($"Expired Units (Spoilage): {spoilage}");
                        Console.WriteLine($"Low Stock Alerts (Restock): {restockCount} items");
                        Console.WriteLine("--------------------------\n");
                    }
                }
            }
        }

        static void PromptAddRecord()
        {
            Console.WriteLine("\n--- Add New Inventory Item ---");
            Console.Write("Enter Item Name: "); // item name prompt
            string name = Console.ReadLine();

            Console.Write("Enter Item Quantity: "); // item quantity prompt
            int qty = int.Parse(Console.ReadLine());

            Console.Write("Enter Price: "); //item price prompt
            decimal price = decimal.Parse(Console.ReadLine());

            Console.Write("Enter Expiry-Date (YYYY-MM-DD): "); // expiry date prompt with format
            string expiry = Console.ReadLine();

            CreateRecord(name, qty, price, expiry);
        }

        static void PromptEditPrice()
        {
            Console.Write("Enter Item ID to update: ");
            int id = int.Parse(Console.ReadLine());

            Console.Write("Enter New Price: ");
            decimal newPrice = decimal.Parse(Console.ReadLine());

            EditItemPrice(id, newPrice);
            Console.WriteLine($"Price updated for ID {id}.");
        }

        static void PromptDeleteRecord()
        {
            Console.Write("\n Enter item ID to delete: ");
            int id = int.Parse(Console.ReadLine());

            Console.Write($"Are you certain you want to delete ID {id}? (y/n): ");
            if (Console.ReadLine().ToLower() == "y")
            {
                DeleteRecord(id);
                Console.WriteLine($"Item ID {id} has been deleted");
            }
        }
    }
}
