namespace Domain.Constants
{
    public static class Permissions
    {

        #region Company Permissions
        public const string Companies = "Companies";
        public const string Companies_View = "Companies.View";
        public const string Companies_Create = "Companies.Create";
        public const string Companies_Update = "Companies.Update";
        public const string Companies_Delete = "Companies.Delete";
        #endregion

        #region Partners Permissions
        public const string Partners = "Partners";
        public const string Partners_View = "Partners.View";
        public const string Partners_Create = "Partners.Create";
        public const string Partners_Update = "Partners.Update";
        public const string Partners_Delete = "Partners.Delete";
        #endregion

        #region Services Permissions
        public const string Services = "Services";
        public const string Services_View = "Services.View";
        public const string Services_Create = "Services.Create";
        public const string Services_Update = "Services.Update";
        public const string Services_Delete = "Services.Delete";
        #endregion

        #region Orders Permissions
        public const string Orders = "Orders";
        public const string Orders_View = "Orders.View";
        public const string Orders_Create = "Orders.Create";
        public const string Orders_Update = "Orders.Update";
        public const string Orders_Delete = "Orders.Delete";
        #endregion

        #region Payments Permissions
        public const string Payments = "Payments";
        public const string Payments_View = "Payments.View";
        public const string Payments_Create = "Payments.Create";
        public const string Payments_Update = "Payments.Update";
        public const string Payments_Delete = "Payments.Delete";
        #endregion

        #region Refunds Permissions
        public const string Refunds = "Refunds";
        public const string Refunds_View = "Refunds.View";
        public const string Refunds_Create = "Refunds.Create";
        public const string Refunds_Cancel = "Refunds.Cancel";
        #endregion

        #region Finance (Cashbook) Permissions
        public const string Finance = "Finance";
        public const string Finance_View = "Finance.View";
        public const string Finance_Debts = "Finance.Debts";
        public const string Finance_Income_Create = "Finance.Income.Create";
        public const string Finance_Income_Update = "Finance.Income.Update";
        public const string Finance_Income_Cancel = "Finance.Income.Cancel";
        public const string Finance_Expense_Create = "Finance.Expense.Create";
        public const string Finance_Expense_Update = "Finance.Expense.Update";
        public const string Finance_Expense_Cancel = "Finance.Expense.Cancel";
        public const string Finance_Categories = "Finance.Categories";
        #endregion

        #region Loyalty Permissions
        public const string Loyalty = "Loyalty";
        public const string Loyalty_View = "Loyalty.View";
        public const string Loyalty_Adjust = "Loyalty.Adjust";
        public const string Rewards_Redeem = "Rewards.Redeem";
        #endregion

        #region Promotions Permissions
        public const string Promotions = "Promotions";
        public const string Promotions_View = "Promotions.View";
        public const string Promotions_Create = "Promotions.Create";
        public const string Promotions_Update = "Promotions.Update";
        public const string Promotions_Delete = "Promotions.Delete";
        #endregion

        public static string[] GetAll()
        {
            return new[]
            {
                Companies_View, Companies_Create, Companies_Update, Companies_Delete,
                Partners_View, Partners_Create, Partners_Update, Partners_Delete,
                Services_View, Services_Create, Services_Update, Services_Delete,
                Orders_View, Orders_Create, Orders_Update, Orders_Delete,
                Payments_View, Payments_Create, Payments_Update, Payments_Delete,
                Refunds_View, Refunds_Create, Refunds_Cancel,
                Finance_View, Finance_Debts, Finance_Categories,
                Finance_Income_Create, Finance_Income_Update, Finance_Income_Cancel,
                Finance_Expense_Create, Finance_Expense_Update, Finance_Expense_Cancel,
                Loyalty_View, Loyalty_Adjust, Rewards_Redeem,
                Promotions_View, Promotions_Create, Promotions_Update, Promotions_Delete
            };
        }
    }
}

