namespace BabyTime.Models;

public enum ChecklistCategory
{
    Medisch,
    Administratie,
    Spullen,
    Babykamer,
    Geboorte,
    NaGeboorte,
    Algemeen
}

public enum ChecklistStatus
{
    Open,
    Done,
    Archived
}

public enum ChecklistPriority
{
    Low,
    Normal,
    High
}
