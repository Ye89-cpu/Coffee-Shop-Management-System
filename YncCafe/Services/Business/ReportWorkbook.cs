using CoffeeShopTestDb.ViewModels.Business;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;

namespace CoffeeShopTestDb.Services.Business;

public static class ReportWorkbook
{
    public static byte[] Export(ReportsViewModel m)
    {
        using var book=new XSSFWorkbook();
        var head=book.CreateCellStyle();
        var font=book.CreateFont();
        font.IsBold=true;
        font.Color=IndexedColors.White.Index;
        head.SetFont(font);
        head.FillForegroundColor=IndexedColors.Brown.Index;
        head.FillPattern=FillPattern.SolidForeground;
        ICellStyle Format(string pattern)
        {
            var style=book.CreateCellStyle();
            style.DataFormat=book.CreateDataFormat().GetFormat(pattern);
            return style;
        }
        var amount=Format("#,##0.00;[Red](#,##0.00);0.00");
        var day=Format("yyyy-mm-dd");
        var stamp=Format("yyyy-mm-dd hh:mm:ss");
        var rate=Format("0.0%");
        void Sheet(string name,string[] titles,IEnumerable<object?[]> data)
        {
            var sheet=book.CreateSheet(name);
            var header=sheet.CreateRow(0);
            header.HeightInPoints=23;
            for(int i=0;i<titles.Length;i++)
            {
                var c=header.CreateCell(i);
                c.SetCellValue(titles[i]);
                c.CellStyle=head;
                sheet.SetColumnWidth(i,256*(name=="Summary" ? (i==0?36:88) : i==0?30:Math.Max(21,titles[i].Length+6)));
            }
            int n=0;
            foreach(var values in data)
            {
                var row=sheet.CreateRow(++n);
                for(int i=0;i<values.Length;i++)
                {
                    var c=row.CreateCell(i);
                    switch(values[i])
                    {
                        case DateTime d: c.SetCellValue(d.ToOADate()); c.CellStyle=name=="Daily" ? day:stamp; break;
                        case decimal a: c.SetCellValue((double)a); c.CellStyle=titles[i]=="Margin" ? rate:amount; break;
                        case int k: c.SetCellValue((double)k); break;
                        case long l: c.SetCellValue((double)l); break;
                        default: c.SetCellValue(values[i]?.ToString() ?? "N/A"); break;
                    }
                }
            }
            sheet.CreateFreezePane(0,1);
            if(n>0 && name!="Summary") sheet.SetAutoFilter(new CellRangeAddress(0,n,0,titles.Length-1));
        }
        Sheet("Summary",["Y’NC Cafe · MMK","Value / definition"],new object?[][] {
            ["Period",$"{m.From:yyyy-MM-dd} to {m.To:yyyy-MM-dd} inclusive · server time"],
            ["Payments",m.PaidOrders],["Collected",m.Gross],["Refunds paid in period",m.Refunds],["Net collections",m.Net],
            ["Refunds on selected payments",m.CohortRefunds],["Ingredient costs",m.CohortCost],["Profit after ingredients",m.Margin],
            ["Purchases",m.Suppliers.Sum(x=>x.Total)],["Orders with cost issues",m.MissingCostOrders],
            ["Net collections","Cash and bank payments less refunds issued in the period, including older sales."],
            ["Profit","Selected payments less linked refunds and ingredient costs through the end date."],
            ["Limitations","Excludes rent, payroll and overhead. Purchases are not deducted a second time."],
            ["N/A","Missing or unmatched details. Do not treat missing figures as zero."],
            ["Margin","Profit after ingredients divided by net sales when net sales are positive."] });
        Sheet("Daily",["Date","Collected","Refunds","Net collections"],m.Days.Select(d=>new object?[]{d.Day,d.Gross,d.Refunds,d.Net}));
        Sheet("Methods",["Method","Payments","Collected","Refunds","Net collections"],m.Methods.Select(x=>new object?[]{x.Method,x.Payments,x.Gross,x.Refunds,x.Net}));
        Sheet("Menu profit",["Menu","Menu ID","Units","Sales","Refunds","Net sales","Ingredients","Profit","Margin"],m.Profits.Select(x=>new object?[]{x.Name,x.Id,x.Units,x.Sales,x.Refunds,x.Net,x.Cost,x.Profit,x.Rate}));
        Sheet("Payments",["Paid at","Payment ID","Order ID","Method","Provider","Collected","Linked refunds","Ingredients","Profit"],m.Collections.Select(x=>new object?[]{x.PaidAt,x.PaymentId,x.OrderId,x.Method,x.Provider??"—",x.Amount,x.Refunds,x.Cost,x.Profit}));
        Sheet("Refunds",["Returned at","Refund ID","Payment ID","Method","Returned"],m.AllRefunds.Select(x=>new object?[]{x.Date,x.RefundId,x.PaymentId,x.Method,x.Amount}));
        Sheet("Purchases",["Supplier","Deliveries","Cost"],m.Suppliers.Select(x=>new object?[]{x.Name,x.Deliveries,x.Total}));
        using var output=new MemoryStream();
        book.Write(output);
        return output.ToArray();
    }
}
