using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// PERSIST-06: <c>usp_FamilyChild_LunarCalendar</c> took DAY()/MONTH() of Shamsi strings — an implicit Gregorian
    /// conversion that fails for Shamsi day 31 of months 2/4/6 (e.g. 1403/02/31) and depends on DATEFORMAT — and
    /// INNER JOINed both parents, so single-parent families never got events. Day/month now come from the string
    /// positions (yyyy/MM/dd, validated with LIKE + TRY_CONVERT), parents are LEFT JOINed (ids 0 / names '' when absent).
    /// Also fixed: a window inside one month matched every earlier birthday of that month, and a month-anniversary
    /// window crossing a month end (28 .. 04) matched nothing.
    /// The procedure was created by InitScripts (not edited); Down restores that definition.
    /// </summary>
    public partial class FixLunarCalendarShamsiParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR ALTER PROC [base].[usp_FamilyChild_LunarCalendar]
@TenantId int,
@TodaySh VARCHAR(10),
@NextNDays date,
@NextNDaysSh VARCHAR(10)
AS
SET NOCOUNT ON;
DECLARE @Today date = CONVERT(DATE, GETDATE())
-- Shamsi parts by position (yyyy/MM/dd); DAY()/MONTH() would convert the string as a Gregorian date.
DECLARE @TodaySh_Day INT = TRY_CONVERT(INT, SUBSTRING(@TodaySh, 9, 2))
DECLARE @TodaySh_Month INT = TRY_CONVERT(INT, SUBSTRING(@TodaySh, 6, 2))
DECLARE @NextNDaysSh_Day INT = TRY_CONVERT(INT, SUBSTRING(@NextNDaysSh, 9, 2))
DECLARE @NextNDaysSh_Month INT = TRY_CONVERT(INT, SUBSTRING(@NextNDaysSh, 6, 2))

DECLARE @FamilyChild TABLE(ChildId BIGINT, FamilyId BIGINT, ChildName NVARCHAR(1001), BirthDate VARCHAR(10),
                           BirthDate_Day INT, BirthDateMiladi DATE, IsBirthDate BIT, OrderBy int)

-- children with a month-anniversary (first year)
;WITH lunar AS
(
    SELECT c.Id, c.FamilyId, c.BirthDate, c.FirstName, c.BirthDateMiladi,
           TRY_CONVERT(INT, SUBSTRING(c.BirthDate, 9, 2)) BirthDate_Day
    FROM base.Child c
    INNER JOIN base.Family f ON c.FamilyId = f.Id
    WHERE c.TenantId = @TenantId AND c.Deleted = 0 AND f.Deleted = 0 AND f.Active = 1
      AND c.BirthDateMiladi IS NOT NULL
      AND DATEDIFF(day, c.BirthDateMiladi, @Today) <= 365
      AND c.BirthDateMiladi <= @Today
      AND c.BirthDate LIKE '[0-9][0-9][0-9][0-9]/[0-9][0-9]/[0-9][0-9]'
)
INSERT INTO @FamilyChild (FamilyId, ChildName, BirthDate, BirthDate_Day, ChildId, BirthDateMiladi, IsBirthDate, OrderBy)
SELECT lunar.FamilyId, lunar.FirstName, lunar.BirthDate, lunar.BirthDate_Day, lunar.Id, lunar.BirthDateMiladi,
       (CASE WHEN DATEDIFF(MONTH, lunar.BirthDateMiladi, @NextNDays) = 12 THEN 1 ELSE 0 END),
       (CASE WHEN lunar.BirthDate_Day >= @TodaySh_Day AND lunar.BirthDate_Day < 30 THEN 1 ELSE 2 END)
FROM lunar
-- day-of-month window; it may wrap past the end of the month (e.g. 28 .. 04)
WHERE (@TodaySh_Day <= @NextNDaysSh_Day AND lunar.BirthDate_Day BETWEEN @TodaySh_Day AND @NextNDaysSh_Day)
   OR (@TodaySh_Day > @NextNDaysSh_Day AND (lunar.BirthDate_Day >= @TodaySh_Day OR lunar.BirthDate_Day <= @NextNDaysSh_Day))

-- children with a birthday (after the first year)
;WITH birthdate AS
(
    SELECT fc.Id, fc.FamilyId, fc.BirthDate, fc.FirstName, fc.BirthDateMiladi,
           TRY_CONVERT(INT, SUBSTRING(fc.BirthDate, 9, 2)) BirthDate_Day,
           TRY_CONVERT(INT, SUBSTRING(fc.BirthDate, 6, 2)) BirthDate_Month
    FROM base.Child fc
    INNER JOIN base.Family f ON fc.FamilyId = f.Id
    WHERE fc.TenantId = @TenantId AND fc.Deleted = 0 AND f.Deleted = 0 AND f.Active = 1
      AND fc.BirthDateMiladi IS NOT NULL
      AND DATEDIFF(day, fc.BirthDateMiladi, @Today) > 365
      AND fc.BirthDate LIKE '[0-9][0-9][0-9][0-9]/[0-9][0-9]/[0-9][0-9]'
)
INSERT INTO @FamilyChild (FamilyId, ChildName, BirthDate, BirthDate_Day, ChildId, BirthDateMiladi, IsBirthDate, OrderBy)
SELECT birthdate.FamilyId, birthdate.FirstName, birthdate.BirthDate, birthdate.BirthDate_Day, birthdate.Id,
       birthdate.BirthDateMiladi, 1,
       (CASE WHEN birthdate.BirthDate_Day >= @TodaySh_Day AND birthdate.BirthDate_Day < 30 THEN 1 ELSE 2 END)
FROM birthdate
-- window inside one month: between the two days (the OR form matched every earlier day of the month too)
WHERE (@TodaySh_Month = @NextNDaysSh_Month AND birthdate.BirthDate_Month = @TodaySh_Month
       AND birthdate.BirthDate_Day BETWEEN @TodaySh_Day AND @NextNDaysSh_Day)
   OR (@TodaySh_Month <> @NextNDaysSh_Month
       AND ((birthdate.BirthDate_Month = @TodaySh_Month AND birthdate.BirthDate_Day >= @TodaySh_Day)
         OR (birthdate.BirthDate_Month = @NextNDaysSh_Month AND birthdate.BirthDate_Day <= @NextNDaysSh_Day)))

DECLARE @DuplicateCheckFrom DATETIME2 = DATEADD(DAY, -20, @Today)

SELECT
    f.Title FamilyTitle,
    ISNULL(mother.FirstName + ' ' + mother.LastName, N'') MotherName,
    ISNULL(father.FirstName + ' ' + father.LastName, N'') FatherName,
    mother.Mobile MotherMobile,
    father.Mobile FatherMobile,
    ISNULL(father.Id, 0) FatherId,
    ISNULL(mother.Id, 0) MotherId,
    fc.ChildName,
    fc.BirthDate,
    (CASE WHEN fc.IsBirthDate = 1 THEN 'Mahgard_Year' ELSE 'Mahgard_' + CONVERT(VARCHAR(5), DATEDIFF(MONTH, fc.BirthDateMiladi, @NextNDays)) END) [Key],
    (CASE WHEN fc.IsBirthDate = 1 THEN N'تولد' ELSE N'ماهگرد ' + CONVERT(VARCHAR(5), DATEDIFF(MONTH, fc.BirthDateMiladi, @NextNDays)) + N' ام' END) [DESC],
    OrderBy
FROM @FamilyChild fc
INNER JOIN base.Family f ON fc.FamilyId = f.Id
LEFT JOIN base.Person mother ON mother.Id = f.MotherId
LEFT JOIN base.Person father ON father.Id = f.FatherId
WHERE (mother.Id IS NOT NULL OR father.Id IS NOT NULL)
  AND NOT EXISTS
(
    SELECT 1
    FROM base.Notification n
    INNER JOIN base.NotificationTemplate t ON t.Id = n.TemplateId
    WHERE n.TenantId = @TenantId
      AND n.Deleted = 0
      AND t.[Key] LIKE 'Mahgard_%'
      AND n.PersonId IN (f.MotherId, f.FatherId)
      AND n.CreationTime >= @DuplicateCheckFrom
)
ORDER BY OrderBy, fc.BirthDate_Day
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Back to the InitScripts definition.
            migrationBuilder.Sql(@"
CREATE OR ALTER PROC [base].[usp_FamilyChild_LunarCalendar]
@TenantId int,
@TodaySh VARCHAR(10),
@NextNDays date,
@NextNDaysSh VARCHAR(10)
AS
DECLARE @Today date=convert(DATE,GETDATE())
DECLARE @TodaySh_Day INT=DAY(@TodaySh)
DECLARE @TodaySh_Month INT=MONTH(@TodaySh)
DECLARE @NextNDaysSh_Day INT=DAY(@NextNDaysSh)
DECLARE @NextNDaysSh_Month INT=MONTH(@NextNDaysSh)
DECLARE @FamilyChild TABLE(ChildId BIGINT,FamilyId BIGINT,ChildName NVARCHAR(1001),BirthDate VARCHAR(10),BirthDateMiladi DATE,IsBirthDate BIT,OrderBy int)
;WITH lunar AS
(
	SELECT c.Id, c.FamilyId, c.BirthDate, c.FirstName, c.BirthDateMiladi, CONVERT(INT,SUBSTRING(c.BirthDate,9,2)) BirthDate_Day
	FROM base.Child c INNER JOIN base.Family f ON c.FamilyId=f.Id
	WHERE c.TenantId = @TenantId and c.Deleted = 0 and f.Deleted = 0 and f.Active = 1 AND c.BirthDateMiladi IS NOT NULL AND
	      DATEDIFF(day,c.BirthDateMiladi,@Today)<=365 AND c.BirthDateMiladi<=@Today AND LEN(RTRIM(RTRIM(c.BirthDate)))=10
)
INSERT INTO @FamilyChild (FamilyId, ChildName, BirthDate, ChildId, BirthDateMiladi, IsBirthDate, OrderBy)
SELECT lunar.FamilyId, lunar.FirstName, lunar.BirthDate, lunar.Id, lunar.BirthDateMiladi,
	(CASE WHEN DATEDIFF(MONTH,lunar.BirthDateMiladi,@NextNDays)=12 THEN 1 ELSE 0 end),
	(CASE WHEN lunar.BirthDate_Day>=@TodaySh_Day AND lunar.BirthDate_Day<30 THEN 1 ELSE 2 end)
FROM lunar WHERE lunar.BirthDate_Day>=@TodaySh_Day AND lunar.BirthDate_Day<=@NextNDaysSh_Day
;WITH birthdate AS
(
	SELECT fc.Id, fc.FamilyId, fc.BirthDate, fc.FirstName, fc.BirthDateMiladi,
		CONVERT(INT,SUBSTRING(fc.BirthDate,9,2)) BirthDate_Day, CONVERT(INT,SUBSTRING(fc.BirthDate,6,2)) BirthDate_Month
	FROM base.Child fc INNER JOIN base.Family f ON fc.FamilyId=f.Id
	WHERE fc.TenantId = @TenantId and fc.Deleted = 0 and f.Deleted = 0 and f.Active = 1 AND fc.BirthDateMiladi IS NOT NULL AND
	      DATEDIFF(day,fc.BirthDateMiladi,@Today)>365
)
INSERT INTO @FamilyChild (FamilyId, ChildName, BirthDate, ChildId, BirthDateMiladi, IsBirthDate, OrderBy)
SELECT birthdate.FamilyId, birthdate.FirstName, birthdate.BirthDate, birthdate.Id, birthdate.BirthDateMiladi, 1,
	(CASE WHEN birthdate.BirthDate_Day>=@TodaySh_Day AND birthdate.BirthDate_Day<30 THEN 1 ELSE 2 end)
FROM birthdate
WHERE (birthdate.BirthDate_Month=@TodaySh_Month and birthdate.BirthDate_Day>=@TodaySh_Day) or
	  (birthdate.BirthDate_Month=@NextNDaysSh_Month AND birthdate.BirthDate_Day<=@NextNDaysSh_Day)
DECLARE @DuplicateCheckFrom DATETIME2 = DATEADD(DAY,-20,@Today)
SELECT f.Title FamilyTitle, mother.FirstName + ' ' + mother.LastName MotherName, father.FirstName + ' ' + father.LastName FatherName,
	mother.Mobile MotherMobile, father.Mobile FatherMobile, father.Id FatherId, mother.Id MotherId, fc.ChildName, fc.BirthDate,
	(CASE WHEN fc.IsBirthDate=1 THEN 'Mahgard_Year' ELSE 'Mahgard_'+CONVERT(VARCHAR(5),DATEDIFF(MONTH,fc.BirthDateMiladi,@NextNDays)) end) [Key],
	(CASE WHEN fc.IsBirthDate=1 THEN N'تولد' ELSE N'ماهگرد '+ CONVERT(VARCHAR(5),DATEDIFF(MONTH,fc.BirthDateMiladi,@NextNDays))+N' ام' end) [DESC],
	OrderBy
FROM @FamilyChild fc
INNER JOIN base.Family f INNER JOIN base.Person mother on mother.Id = f.MotherId INNER JOIN base.Person father on father.Id = f.FatherId ON fc.FamilyId=f.Id
WHERE NOT EXISTS
(
	SELECT 1 FROM base.Notification n INNER JOIN base.NotificationTemplate t ON t.Id = n.TemplateId
	WHERE n.TenantId = @TenantId AND n.Deleted = 0 AND t.[Key] LIKE 'Mahgard_%' AND n.PersonId IN (f.MotherId, f.FatherId)
	  AND n.CreationTime >= @DuplicateCheckFrom
)
ORDER BY OrderBy,DAY(fc.BirthDate)
");
        }
    }
}
