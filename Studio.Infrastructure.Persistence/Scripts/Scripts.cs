using Microsoft.EntityFrameworkCore.Migrations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Studio.Infrastructure.Persistence.Scripts
{
    internal class Scripts
    {
        /// <inheritdoc />
        protected /*override*/ void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
       @"
CREATE VIEW base.Vi_Family
AS
SELECT 
	f.Id,
	f.TenantId,
	f.Title,
	f.Active,
	f.CreationTime,
	f.CreatedById,
	f.DiscoveryMethodId,
	ISNULL(father.FirstName + ' ' + father.LastName,'-') FatherFullName,
	ISNULL(mother.FirstName + ' ' + mother.LastName,'-') MotherFullName,
	ISNULL(father.Mobile,'-') FatherMobile,
	ISNULL(mother.Mobile,'-') MotherMobile,
	creator.FirstName + ' ' + creator.LastName CreatorFullName
FROM base.Family f
LEFT JOIN base.Person father on father.Id = f.FatherId
LEFT JOIN base.Person mother on mother.Id = f.MotherId
INNER JOIN base.Person creator on creator.Id = f.CreatedById
WHERE f.Deleted = 0
            ");


            migrationBuilder.Sql(
@"
CREATE PROC [base].[usp_FamilyChild_LunarCalendar]
@TenantId int,
@TodaySh VARCHAR(10),
@NextNDays date,
@NextNDaysSh VARCHAR(10)
AS
DECLARE @True BIT = 1
DECLARE @False BIT = 0
DECLARE @Today date=convert(DATE,GETDATE())
DECLARE @TodaySh_Day INT=DAY(@TodaySh)
DECLARE @TodaySh_Month INT=MONTH(@TodaySh)

DECLARE @NextNDaysSh_Day INT=DAY(@NextNDaysSh)
DECLARE @NextNDaysSh_Month INT=MONTH(@NextNDaysSh)

DECLARE @FamilyChild TABLE(ChildId UniqueIdentifier,FamilyId UniqueIdentifier,ChildName NVARCHAR(1001),BirthDate VARCHAR(10),BirthDateMiladi DATE,IsBirthDate BIT,OrderBy int)

--اونهایی که ماهگردشون هست
;WITH lunar AS
(
	SELECT 
		c.Id,
		c.FamilyId,
		c.BirthDate,
		c.FirstName,
		c.BirthDateMiladi,
		DAY(c.BirthDate) BirthDate_Day
	FROM base.Child c
	INNER JOIN base.Family f
	ON c.FamilyId=f.Id
	WHERE c.TenantId = @TenantId and c.Deleted = 0 and f.Deleted = 0 and
	f.Active = 1 AND
		  c.BirthDateMiladi IS NOT NULL AND	
		  DATEDIFF(day,c.BirthDateMiladi,@Today)<=365 AND
          c.BirthDateMiladi<=@Today
)
INSERT INTO @FamilyChild
(
    FamilyId,
    ChildName,
    BirthDate,
	ChildId,
	BirthDateMiladi,
	IsBirthDate,
	OrderBy
)
SELECT 
	lunar.FamilyId,
	lunar.FirstName,
	lunar.BirthDate,
	lunar.Id,
	lunar.BirthDateMiladi,
	(CASE WHEN DATEDIFF(MONTH,lunar.BirthDateMiladi,@NextNDays)=12 THEN 1 ELSE 0 end),
	(CASE WHEN lunar.BirthDate_Day>=@TodaySh_Day AND lunar.BirthDate_Day<30 THEN 1 ELSE 2 end)
FROM lunar
	WHERE lunar.BirthDate_Day>=@TodaySh_Day AND
		  lunar.BirthDate_Day<=@NextNDaysSh_Day

--اونهایی که ماهگردشون هست
;WITH birthdate AS
(
	SELECT 
		fc.Id,
		fc.FamilyId,
		fc.BirthDate,
		fc.FirstName,
		fc.BirthDateMiladi,
		DAY(fc.BirthDate) BirthDate_Day,
		Month(fc.BirthDate) BirthDate_Month
	FROM base.Child fc
	INNER JOIN base.Family f
	ON fc.FamilyId=f.Id
	WHERE 
	fc.TenantId = @TenantId and fc.Deleted = 0 and f.Deleted = 0 and
	f.Active = 1 AND
		  fc.BirthDateMiladi IS NOT NULL AND	
		  DATEDIFF(day,fc.BirthDateMiladi,@Today)>365
)
INSERT INTO @FamilyChild
(
    FamilyId,
    ChildName,
    BirthDate,
	ChildId,
	BirthDateMiladi,
	IsBirthDate,
	OrderBy
)
SELECT 
	birthdate.FamilyId,
	birthdate.FirstName,
	birthdate.BirthDate,
	birthdate.Id,
	birthdate.BirthDateMiladi,
	1,
	(CASE WHEN birthdate.BirthDate_Day>=@TodaySh_Day AND birthdate.BirthDate_Day<30 THEN 1 ELSE 2 end)
FROM birthdate
	WHERE (birthdate.BirthDate_Month=@TodaySh_Month and birthdate.BirthDate_Day>=@TodaySh_Day) or
		  (birthdate.BirthDate_Month=@NextNDaysSh_Month AND birthdate.BirthDate_Day<=@NextNDaysSh_Day)


SELECT 
	f.Title FamilyTitle,
	mother.FirstName + ' ' + mother.LastName MotherName,
	father.FirstName + ' ' + father.LastName FatherName,
	mother.Mobile MotherMobile,
	father.Mobile FatherMobile,
	father.Id FatherId,
	mother.Id MotherId,
	fc.ChildName,
	fc.BirthDate,
	(CASE WHEN fc.IsBirthDate=1 THEN 'Mahgard_Year' ELSE 'Mahgard_'+CONVERT(VARCHAR(5),DATEDIFF(MONTH,fc.BirthDateMiladi,@NextNDays)) end) [Key],
	(CASE WHEN fc.IsBirthDate=1 THEN N'تولد' ELSE N'ماهگرد '+ CONVERT(VARCHAR(5),DATEDIFF(MONTH,fc.BirthDateMiladi,@NextNDays))+N' ام' end) [DESC],
	OrderBy
FROM @FamilyChild fc
INNER JOIN base.Family f
INNER JOIN base.Person mother on mother.Id = f.MotherId
INNER JOIN base.Person father on father.Id = f.FatherId
ON fc.FamilyId=f.Id
ORDER BY OrderBy,DAY(fc.BirthDate)

            ");

        }

        /// <inheritdoc />
        protected /*override*/ void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("drop proc [base].[usp_FamilyChild_LunarCalendar]");
            migrationBuilder.Sql("drop view [base].[Vi_Family]");
        }
    }
}
