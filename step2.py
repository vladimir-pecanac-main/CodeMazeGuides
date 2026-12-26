"""Runs the public folders of the series against SQL Server LocalDB. For a GitHub Windows runner only."""
import json
import os
import pathlib
import subprocess
import sys
import time
import urllib.error
import urllib.request

if os.environ.get("GITHUB_ACTIONS") != "true":
    sys.exit("GitHub runner only")

ROOT = pathlib.Path(__file__).resolve().parent
JOHN = "660ed4cd-1361-4216-9faa-9636e4df681a"
JANE = "410c14e3-e6df-45b8-8c6f-1e19aed675ac"
MIKE = "4addc421-0937-45cb-b55c-200b45c6caca"


def say(text=""):
    print(text, flush=True)


def step(text):
    say()
    say(f"=================== {text}")


def run(command, folder, quiet=False):
    say(f"$ {command}")
    result = subprocess.run(command, cwd=folder, shell=True, text=True, encoding="utf-8", errors="replace",
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if not quiet:
        say(result.stdout.rstrip())
    say(f"exit code {result.returncode}")


def powershell(*arguments):
    result = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(ROOT / "query.ps1"), *arguments],
                            text=True, encoding="utf-8", errors="replace", stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    say(result.stdout.rstrip())


def rows(title, sql, database="CodeMaze"):
    say(f"--- {title}")
    powershell("-Sql", sql, "-Database", database)


def databases():
    rows("databases", "SELECT name FROM sys.databases WHERE name = 'CodeMaze'", "master")


def columns():
    rows("columns", "SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH AS MAXLEN, IS_NULLABLE, COLUMN_DEFAULT "
                    "FROM INFORMATION_SCHEMA.COLUMNS ORDER BY TABLE_NAME, ORDINAL_POSITION")


def foreign_keys():
    rows("foreign keys", "SELECT name, OBJECT_NAME(parent_object_id) AS TableName, OBJECT_NAME(referenced_object_id) AS ReferencedTable, "
                         "delete_referential_action_desc AS OnDelete FROM sys.foreign_keys ORDER BY name")


def indexes():
    rows("keys and indexes", "SELECT t.name AS TableName, i.name AS IndexName, i.is_primary_key, i.is_unique FROM sys.indexes i "
                             "JOIN sys.tables t ON t.object_id = i.object_id WHERE i.name IS NOT NULL ORDER BY t.name, i.name")


def history():
    rows("history", "SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory ORDER BY MigrationId")


def student_rows(deleted=True):
    extra = ", Deleted" if deleted else ""
    rows("Student", f"SELECT Name, Age, IsRegularStudent{extra}, StudentId FROM Student ORDER BY Name")
    rows("StudentDetails", "SELECT d.Address, d.AdditionalInformation, s.Name AS Student, d.StudentDetailsId FROM StudentDetails d "
                           "JOIN Student s ON s.StudentId = d.StudentId ORDER BY s.Name")
    rows("Evaluation", "SELECT s.Name AS Student, e.Grade, e.AdditionalExplanation, e.EvaluationId FROM Evaluation e "
                       "JOIN Student s ON s.StudentId = e.StudentId ORDER BY s.Name, e.Grade")
    rows("StudentSubject", "SELECT s.Name AS Student, u.SubjectName FROM StudentSubject x JOIN Student s ON s.StudentId = x.StudentId "
                           "JOIN Subject u ON u.SubjectId = x.SubjectId ORDER BY s.Name, u.SubjectName")
    rows("all rows of each table", "SELECT (SELECT COUNT(*) FROM Student) AS Student, (SELECT COUNT(*) FROM StudentDetails) AS StudentDetails, "
                                   "(SELECT COUNT(*) FROM Evaluation) AS Evaluation, (SELECT COUNT(*) FROM StudentSubject) AS StudentSubject, "
                                   "(SELECT COUNT(*) FROM Subject) AS Subject")


class Server:
    """`dotnet run` in the EFCoreApp folder, as a reader does it, with the address of launchSettings.json."""

    def __init__(self, folder):
        self.folder = folder / "EFCoreApp"
        profile = json.loads((self.folder / "Properties" / "launchSettings.json").read_text(encoding="utf-8-sig"))
        self.address = profile["profiles"]["http"]["applicationUrl"]
        self.log = self.folder / "server.log"

    def __enter__(self):
        say("$ dotnet run")
        self.file = open(self.log, "wb")
        self.process = subprocess.Popen(["dotnet", "run"], cwd=self.folder, stdout=self.file, stderr=subprocess.STDOUT)
        self.position = 0
        for _ in range(240):
            if b"Application started" in self.log.read_bytes() or self.process.poll() is not None:
                break
            time.sleep(0.5)
        say(self.new_lines())
        return self

    def new_lines(self):
        size = -1
        while size != self.log.stat().st_size:
            size = self.log.stat().st_size
            time.sleep(0.4)
        text = self.log.read_bytes()[self.position:size]
        self.position = size
        return text.decode("utf-8", errors="replace").replace("\r", "").rstrip()

    def request(self, method, path, body=None, note=""):
        say()
        say(f"=== {method} {path}" + (f"   {body}" if body is not None else "") + (f"   ({note})" if note else ""))
        data = body.encode() if body is not None else None
        request = urllib.request.Request(self.address + path, data=data, method=method, headers={"Content-Type": "application/json"} if data else {})
        try:
            response = urllib.request.urlopen(request, timeout=60)
        except urllib.error.HTTPError as error:
            response = error
        text = response.read().decode("utf-8")
        say(f"status {response.status}")
        if response.headers.get("Location"):
            say(f"Location: {response.headers['Location']}")
        try:
            say("answer " + json.dumps(json.loads(text), ensure_ascii=False))
        except ValueError:
            say("answer " + (text[:600] if text else "(empty)"))
        log = self.new_lines()
        say(f"commands {log.count('Executed DbCommand')}")
        if log:
            say("\n".join(line for line in log.split("\n") if not line.lstrip().startswith("at ")))
        try:
            return json.loads(text)
        except ValueError:
            return None

    def __exit__(self, *_):
        subprocess.run(["taskkill", "/F", "/T", "/PID", str(self.process.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        self.process.wait(timeout=30)
        self.file.close()


def part1():
    step("part 1, EFCoreGettingStarted")
    folder = ROOT / "public" / "EFCoreGettingStarted"
    with Server(folder) as server:
        server.request("GET", "/api/values")
    databases()


def part2():
    step("part 2, EFCoreNonrelationalConfiguration")
    folder = ROOT / "public" / "EFCoreNonrelationalConfiguration"
    app = folder / "EFCoreApp"
    with Server(folder) as server:
        server.request("GET", "/api/values")
    databases()
    run("dotnet add package Microsoft.EntityFrameworkCore.Design --version 11.0.1", app, quiet=True)
    run("dotnet ef migrations add CreateStudentTable", app)
    say(next((app / "Migrations").glob("*_CreateStudentTable.cs")).read_text(encoding="utf-8-sig"))
    run("dotnet ef database update", app)
    columns()
    indexes()
    history()
    rows("a row from outside EF Core, without IsRegularStudent",
         "INSERT INTO Student (StudentId, Name) VALUES ('11111111-1111-1111-1111-111111111111', N'From outside'); SELECT * FROM Student")
    run("dotnet ef database drop --force", app, quiet=True)
    databases()


def part4():
    step("part 4, EFCoreRelationships")
    folder = ROOT / "public" / "EFCoreRelationships"
    app = folder / "EFCoreApp"
    databases()
    run("dotnet restore", app, quiet=True)
    run("dotnet ef database update", app)
    columns()
    foreign_keys()
    indexes()
    history()
    run("dotnet ef migrations has-pending-model-changes", app)

    step("part 4, the Restrict step")
    configuration = folder / "Entities" / "Configuration" / "StudentConfiguration.cs"
    text = configuration.read_bytes()
    changed = text.replace(b".HasForeignKey(s => s.StudentId);", b".HasForeignKey(s => s.StudentId)\n            .OnDelete(DeleteBehavior.Restrict);")
    say(f"OnDelete(DeleteBehavior.Restrict) added: {changed != text}")
    configuration.write_bytes(changed)
    run("dotnet ef migrations add StudentEvaluationRestrictDelete", app)
    say(next((app / "Migrations").glob("*_StudentEvaluationRestrictDelete.cs")).read_text(encoding="utf-8-sig"))
    run("dotnet ef migrations script ManyToManyRelationship StudentEvaluationRestrictDelete", app)
    run("dotnet ef migrations remove", app)
    say("--- files")
    say("\n".join(sorted(p.name for p in (app / "Migrations").iterdir())))
    configuration.write_bytes(text)
    say("the OnDelete line is out again")
    run("dotnet ef migrations has-pending-model-changes", app)
    run("git status --short -- .", folder)
    run("dotnet ef database update", app)
    foreign_keys()
    run("dotnet ef database drop --force", app, quiet=True)
    databases()


def part5():
    step("part 5, EFCoreQueries")
    folder = ROOT / "public" / "EFCoreQueries"
    app = folder / "EFCoreApp"
    run("dotnet restore", app, quiet=True)
    run("dotnet ef database update", app)
    history()
    rows("Student", "SELECT * FROM Student ORDER BY Name")
    rows("StudentDetails", "SELECT * FROM StudentDetails")
    rows("Evaluation", "SELECT * FROM Evaluation ORDER BY StudentId, Grade")
    rows("Subject", "SELECT * FROM Subject ORDER BY SubjectName")
    rows("StudentSubject", "SELECT * FROM StudentSubject ORDER BY StudentId, SubjectId")

    with Server(folder) as server:
        server.request("GET", "/api/values/procedure", note="the procedure does not exist yet")
        say()
        say("--- MyCustomProcedure.sql")
        powershell("-Script", str(folder / "MyCustomProcedure.sql"), "-Database", "CodeMaze")
        rows("procedures", "SELECT SCHEMA_NAME(schema_id) AS SchemaName, name FROM sys.procedures")
        for path in ["", "/include", "/then-include", "/explicit-loading", "/explicit-loading-query", "/select",
                     "/client-evaluation", "/from-sql", "/procedure", "/from-sql-include"]:
            server.request("GET", "/api/values" + path)
        server.request("PUT", "/api/values/execute-sql")
        rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
        server.request("PUT", "/api/values/reload")
        rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
    run("dotnet ef database drop --force", app, quiet=True)
    databases()


def part6():
    step("part 6, EFCoreModifyingData")
    folder = ROOT / "public" / "EFCoreModifyingData"
    app = folder / "EFCoreApp"
    run("dotnet restore", app, quiet=True)
    run("dotnet ef database update", app)
    history()
    rows("the Deleted column", "SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE, COLUMN_DEFAULT FROM INFORMATION_SCHEMA.COLUMNS "
                               "WHERE TABLE_NAME = 'Student' ORDER BY ORDINAL_POSITION")
    student_rows()

    with Server(folder) as server:
        base = "/api/values"

        created = server.request("POST", base, '{ "name": "New Student", "age": 22 }')
        student_rows()
        server.request("POST", base, '{ "age": 22 }')
        server.request("POST", base, "null")
        server.request("POST", base, '{ "name": "New Student", "evaluations": null }')
        server.request("POST", base, '{ "name": "Hidden", "deleted": true }', note="a client sends deleted")
        server.request("GET", base + "/" + created["id"])

        server.request("POST", base + "/postrange", '[{ "name": "Student 1", "age": 20 }, { "name": "Student 2", "age": 21 }]')
        student_rows()
        related = server.request("POST", base + "/relationship", '{ "name": "Student with details", "age": 23 }')
        student_rows()
        server.request("GET", base + "/" + related["id"])

        server.request("PUT", f"{base}/{JOHN}", '{ "name": "John Doe updated", "age": 30, "isRegularStudent": true }', "only the name is new")
        student_rows()
        server.request("PUT", f"{base}/{JOHN}", '{ "name": "John Doe updated", "age": 30, "isRegularStudent": true }', "nothing is new")
        server.request("PUT", f"{base}/00000000-0000-0000-0000-000000000001", '{ "name": "Nobody" }', "an id that does not exist")

        server.request("PUT", f"{base}/{JOHN}/relationship", '{ "name": "John Doe updated", "age": 30, "isRegularStudent": true }', "no details yet")
        server.request("POST", f"{base}/{JOHN}/relationship", note="no details yet")
        student_rows()
        server.request("PUT", f"{base}/{JOHN}/relationship", '{ "name": "John Doe updated 2", "age": 30, "isRegularStudent": true }')
        student_rows()
        server.request("GET", f"{base}/{JOHN}")
        server.request("POST", f"{base}/{JOHN}/relationship", note="details are there already")
        student_rows()

        server.request("PUT", base + "/disconnected", f'{{ "id": "{JOHN}", "name": "Student updated 3", "age": "22", "isRegularStudent": false }}')
        student_rows()
        server.request("PUT", base + "/disconnected", '{ "id": "eacdbbce-b047-43e1-92d2-fe5fa1bd03a4", "name": "Nobody" }')
        server.request("PUT", base + "/disconnected", '{ "name": "Nobody" }')

        server.request("DELETE", f"{base}/{JOHN}/soft")
        student_rows()
        server.request("GET", base + "/without-deleted")
        server.request("GET", base + "/with-deleted")
        server.request("GET", f"{base}/{JOHN}", note="soft-deleted")
        say()
        say("--- MyCustomProcedure.sql")
        powershell("-Script", str(folder / "MyCustomProcedure.sql"), "-Database", "CodeMaze")
        server.request("GET", base + "/procedure")

        server.request("DELETE", f"{base}/{JANE}", note="one evaluation, two subjects")
        student_rows()
        server.request("POST", f"{base}/{MIKE}/relationship")
        server.request("DELETE", f"{base}/{MIKE}/relationship", note="details and one evaluation")
        student_rows()
        server.request("DELETE", f"{base}/{MIKE}", note="not there any more")
    run("dotnet ef database drop --force", app, quiet=True)
    databases()


if __name__ == "__main__":
    for part in (part1, part2, part4, part5, part6):
        try:
            part()
        except Exception as error:
            say(f"SCRIPT ERROR in {part.__name__}: {type(error).__name__}: {error}")

    step("end")
