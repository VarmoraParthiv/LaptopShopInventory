# Add missing columns to Customers table
$dbPath = "C:\Users\BhagawatInfotech\source\repos\LaptopShopInventory\laptopshop.db"

$columns = @("City", "State", "PostalCode")
$columnTypes = @{
	"City" = "VARCHAR(100)"
	"State" = "VARCHAR(50)"
	"PostalCode" = "VARCHAR(20)"
}

# Check existing columns
$existingColumns = & sqlite3 $dbPath "PRAGMA table_info(Customers);" | ForEach-Object { $_.Split("|")[1] }

foreach ($col in $columns) {
	if ($col -notin $existingColumns) {
		Write-Host "Adding column $col..."
		& sqlite3 $dbPath "ALTER TABLE Customers ADD COLUMN $col $($columnTypes[$col]);"
		Write-Host "Column $col added successfully"
	} else {
		Write-Host "Column $col already exists"
	}
}

Write-Host "Done!"
