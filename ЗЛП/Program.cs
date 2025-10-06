using static System.Console;
using static ZLP.Methods;

namespace ЗЛП
{
    class Program
    {
        public static void Main()
        {
            Write("Введите функцию: ");
            Simplex_Method(ReadLine()); 
        }
    }
}
