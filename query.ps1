param([string]$Sql, [string]$Script, [string]$Database = 'Shop')

# Prints the rows of one query as text, or runs a script file batch by batch (it goes on after an error, as sqlcmd and SSMS do).
$connection = New-Object System.Data.SqlClient.SqlConnection "Server=(localdb)\MSSQLLocalDB;Database=$Database;Trusted_Connection=True"
try { $connection.Open() } catch { Write-Output "cannot open: $($_.Exception.InnerException.Message)"; exit 0 }

if ($Script) {
    $batches = [regex]::Split((Get-Content $Script -Raw), '(?m)^GO\s*$') | Where-Object { $_.Trim() }
    $failed = 0
    foreach ($batch in $batches) {
        $command = $connection.CreateCommand()
        $command.CommandText = $batch
        try { [void]$command.ExecuteNonQuery() }
        catch { $failed++; Write-Output "batch failed: $($_.Exception.InnerException.Message)" }
    }
    Write-Output "$($batches.Count) batches, $failed failed"
    exit 0
}

$adapter = New-Object System.Data.SqlClient.SqlDataAdapter $Sql, $connection
$table = New-Object System.Data.DataTable
try { [void]$adapter.Fill($table) } catch { Write-Output "query failed: $($_.Exception.InnerException.Message)"; exit 0 }

Write-Output ($table.Columns.ColumnName -join ' | ')
foreach ($row in $table.Rows) {
    Write-Output (($row.ItemArray | ForEach-Object { if ($_ -is [DBNull]) { 'NULL' } else { [string]::Format([Globalization.CultureInfo]::InvariantCulture, '{0}', $_) } }) -join ' | ')
}
Write-Output "($($table.Rows.Count) rows)"
