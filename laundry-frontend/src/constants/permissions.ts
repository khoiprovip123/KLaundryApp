/**
 * Permissions constants - Đồng bộ với backend
 */
export const Permissions = {
  // Companies
  Companies_View: 'Companies.View',
  Companies_Create: 'Companies.Create',
  Companies_Update: 'Companies.Update',
  Companies_Delete: 'Companies.Delete',

  // Partners
  Partners_View: 'Partners.View',
  Partners_Create: 'Partners.Create',
  Partners_Update: 'Partners.Update',
  Partners_Delete: 'Partners.Delete',

  // Services
  Services_View: 'Services.View',
  Services_Create: 'Services.Create',
  Services_Update: 'Services.Update',
  Services_Delete: 'Services.Delete',

  // Orders
  Orders_View: 'Orders.View',
  Orders_Create: 'Orders.Create',
  Orders_Update: 'Orders.Update',
  Orders_Delete: 'Orders.Delete',

  // Payments
  Payments_View: 'Payments.View',
  Payments_Create: 'Payments.Create',
  Payments_Update: 'Payments.Update',
  Payments_Delete: 'Payments.Delete',

  // Refunds
  Refunds_View: 'Refunds.View',
  Refunds_Create: 'Refunds.Create',
  Refunds_Cancel: 'Refunds.Cancel',

  // Finance (Cashbook)
  Finance_View: 'Finance.View',
  Finance_Debts: 'Finance.Debts',
  Finance_Categories: 'Finance.Categories',
  Finance_Income_Create: 'Finance.Income.Create',
  Finance_Income_Update: 'Finance.Income.Update',
  Finance_Income_Cancel: 'Finance.Income.Cancel',
  Finance_Expense_Create: 'Finance.Expense.Create',
  Finance_Expense_Update: 'Finance.Expense.Update',
  Finance_Expense_Cancel: 'Finance.Expense.Cancel',

  // Loyalty
  Loyalty_View: 'Loyalty.View',
  Loyalty_Adjust: 'Loyalty.Adjust',
  Rewards_Redeem: 'Rewards.Redeem',

  // Promotions
  Promotions_View: 'Promotions.View',
  Promotions_Create: 'Promotions.Create',
  Promotions_Update: 'Promotions.Update',
  Promotions_Delete: 'Promotions.Delete',
} as const;

export type Permission = typeof Permissions[keyof typeof Permissions];

