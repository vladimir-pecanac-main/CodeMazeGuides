"""Three open points against SQL Server LocalDB. For a GitHub Windows runner only. Works on copies of the public folders."""
import shutil

from step2 import JANE, MIKE, ROOT, Server, databases, foreign_keys, history, rows, run, say, step, student_rows


def copy(folder, name):
    target = ROOT / "work" / name
    shutil.copytree(ROOT / "public" / folder, target, ignore=shutil.ignore_patterns("bin", "obj", "*.log"))
    run("dotnet restore", target / "EFCoreApp", quiet=True)
    return target


def drop(app):
    run("dotnet ef database drop --force", app, quiet=True)
    databases()


def tables():
    rows("tables", "SELECT name FROM sys.tables ORDER BY name")


def injection():
    step("point 2, the value with a quote")
    app = copy("EFCoreQueries", "injection") / "EFCoreApp"
    run("dotnet ef database update", app, quiet=True)
    rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
    run("dotnet build", ROOT / "Injection")
    run("dotnet run --no-build", ROOT / "Injection")
    drop(app)


def restrict():
    step("point 3, delete with Restrict in place")
    folder = copy("EFCoreModifyingData", "restrict")
    app = folder / "EFCoreApp"
    configuration = folder / "Entities" / "Configuration" / "StudentConfiguration.cs"
    text = configuration.read_bytes()
    changed = text.replace(b".HasForeignKey(s => s.StudentId);", b".HasForeignKey(s => s.StudentId)\n            .OnDelete(DeleteBehavior.Restrict);")
    say(f"OnDelete(DeleteBehavior.Restrict) added: {changed != text}")
    configuration.write_bytes(changed)
    run("dotnet ef migrations add StudentEvaluationRestrictDelete", app)
    run("dotnet ef database update", app)
    foreign_keys()
    with Server(folder) as server:
        server.request("DELETE", f"/api/values/{JANE}", note="one evaluation")
        student_rows()
        server.request("POST", f"/api/values/{MIKE}/relationship")
        server.request("DELETE", f"/api/values/{MIKE}/relationship", note="details and one evaluation")
        student_rows()
    drop(app)


def other_history():
    step("point 4a, the database of EFCoreRelationships, then EFCoreQueries with another id of the start migration")
    first = copy("EFCoreRelationships", "relationships") / "EFCoreApp"
    run("dotnet ef database update", first, quiet=True)
    history()
    second = copy("EFCoreQueries", "queries-other-id") / "EFCoreApp"
    designer = next((second / "Migrations").glob("*_CreateStudentTable.Designer.cs"))
    old, new = b'[Migration("20261226182420_CreateStudentTable")]', b'[Migration("20261226100000_CreateStudentTable")]'
    text = designer.read_bytes()
    say(f"start migration has another id: {old in text}")
    designer.write_bytes(text.replace(old, new))
    run("dotnet ef migrations list", second)
    run("dotnet ef database update", second)
    history()
    tables()
    rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
    say("--- database drop, then the same command")
    run("dotnet ef database drop --force", second)
    run("dotnet ef database update", second)
    history()
    rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
    drop(second)

    step("point 4b, the same two folders with the ids as they are")
    run("dotnet ef database update", first, quiet=True)
    third = copy("EFCoreQueries", "queries") / "EFCoreApp"
    run("dotnet ef database update", third)
    history()
    rows("Student", "SELECT Name, Age FROM Student ORDER BY Name")
    drop(third)


for point in (injection, restrict, other_history):
    try:
        point()
    except Exception as error:
        say(f"SCRIPT ERROR in {point.__name__}: {type(error).__name__}: {error}")

step("end")
