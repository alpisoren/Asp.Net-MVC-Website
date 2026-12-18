namespace CorporateWebsite.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class SiteTemasi : DbMigration
    {
        public override void Up()
        {
            AddColumn("dbo.Kimlik", "SiteTemasi", c => c.String(maxLength: 30));
        }
        
        public override void Down()
        {
            DropColumn("dbo.Kimlik", "SiteTemasi");
        }
    }
}
