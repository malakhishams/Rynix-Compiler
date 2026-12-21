using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

public enum Token_Class
{
    // Reserved words
    Main, Void, Array, Init, Int, Float, Bool, Char, String,
    Var, Val, Fun, Class, If, Else, While, For, In,
    Return, True, False, Null, New, Print, Input, Break, Continue,

    // Operators and delimiters (add these as you need them)
    PlusOp, MinusOp, MultiplyOp, DivideOp, ModOp,
    EqualOp, EqualEqualOp, NotEqualOp,
    LessThanOp, GreaterThanOp, LessEqualOp, GreaterEqualOp,
    NotOp, RangeOp,
    LParanthesis, RParanthesis, LBrace, RBrace, LBracket, RBracket,
    Colon, Semicolon, Comma, Dot,

    // Literals and others
    Identifier, IntLiteral, FloatLiteral, StringLiteral, CharLiteral,
    Undefined

    // TODO: replace with rynix reserved keywords
}
namespace JASON_Compiler
{
    

    public class Token
    {
       public string lex;
       public Token_Class token_type;
    }

    public class Scanner
    {
        public List<Token> Tokens = new List<Token>();
        Dictionary<string, Token_Class> ReservedWords = new Dictionary<string, Token_Class>();
        Dictionary<string, Token_Class> Operators = new Dictionary<string, Token_Class>();
        Dictionary<string, Token_Class> Delimiters = new Dictionary<string, Token_Class>();


        public Scanner()
        {
            ReservedWords.Add("main", Token_Class.Main);
            ReservedWords.Add("Void", Token_Class.Void);
            ReservedWords.Add("Array", Token_Class.Array);
            ReservedWords.Add("init", Token_Class.Init);
            ReservedWords.Add("Int", Token_Class.Int);
            ReservedWords.Add("Float", Token_Class.Float);
            ReservedWords.Add("Bool", Token_Class.Bool);
            ReservedWords.Add("Char", Token_Class.Char);
            ReservedWords.Add("String", Token_Class.String);
            ReservedWords.Add("var", Token_Class.Var);
            ReservedWords.Add("val", Token_Class.Val);
            ReservedWords.Add("fun", Token_Class.Fun);
            ReservedWords.Add("class", Token_Class.Class);
            ReservedWords.Add("if", Token_Class.If);
            ReservedWords.Add("else", Token_Class.Else);
            ReservedWords.Add("while", Token_Class.While);
            ReservedWords.Add("for", Token_Class.For);
            ReservedWords.Add("in", Token_Class.In);
            ReservedWords.Add("return", Token_Class.Return);
            ReservedWords.Add("true", Token_Class.True);
            ReservedWords.Add("false", Token_Class.False);
            ReservedWords.Add("null", Token_Class.Null);
            ReservedWords.Add("new", Token_Class.New);
            ReservedWords.Add("print", Token_Class.Print);
            ReservedWords.Add("input", Token_Class.Input);
            ReservedWords.Add("break", Token_Class.Break);
            ReservedWords.Add("continue", Token_Class.Continue);
 
            // Operators
            Operators.Add("+", Token_Class.PlusOp);
            Operators.Add("-", Token_Class.MinusOp);
            Operators.Add("*", Token_Class.MultiplyOp);
            Operators.Add("/", Token_Class.DivideOp);
            Operators.Add("%", Token_Class.ModOp);
            Operators.Add("=", Token_Class.EqualOp);
            Operators.Add("==", Token_Class.EqualEqualOp);
            Operators.Add("!=", Token_Class.NotEqualOp);
            Operators.Add("<", Token_Class.LessThanOp);
            Operators.Add(">", Token_Class.GreaterThanOp);
            Operators.Add("<=", Token_Class.LessEqualOp);
            Operators.Add(">=", Token_Class.GreaterEqualOp);
            Operators.Add("!", Token_Class.NotOp);
            Operators.Add("..", Token_Class.RangeOp);
 
            // Delimiters
            Delimiters.Add("(", Token_Class.LParanthesis);
            Delimiters.Add(")", Token_Class.RParanthesis);
            Delimiters.Add("{", Token_Class.LBrace);
            Delimiters.Add("}", Token_Class.RBrace);
            Delimiters.Add("[", Token_Class.LBracket);
            Delimiters.Add("]", Token_Class.RBracket);
            Delimiters.Add(":", Token_Class.Colon);
            Delimiters.Add(";", Token_Class.Semicolon);
            Delimiters.Add(",", Token_Class.Comma);
            Delimiters.Add(".", Token_Class.Dot);
        }
 


    public void StartScanning(string SourceCode)
        {
            for(int i=0; i<SourceCode.Length;i++)
            {
                int j = i;
                char CurrentChar = SourceCode[i];
                string lex = CurrentChar.ToString();
                int n =  SourceCode.Length;
                char next = (i + 1 < n) ? SourceCode[i + 1] : '\0';

                if (CurrentChar == ' ' || CurrentChar == '\r'|| CurrentChar == '\t' || CurrentChar == '\n')
                    continue;

                // singlr line comment
                else if(CurrentChar == '/' && next == '/' )
                {
                   j = i + 2;
                   while (j < n && SourceCode[j] != '\n')
                    {
                        j++;
                    }
                    i = j - 1;
                    continue;

                }
                // multi-line comment
                else if (CurrentChar == '/' && next == '*')
                {
                    j = i + 2;
                   while (j +1 < n && !(SourceCode[j] == '*' && SourceCode[j+1] == '/'))
                    {
                        j++;
                    }
                    if (j+1 >= n)
                    {
                        Errors.Error_List.Add("unterminated comment");
                        i = n;
                    }
                    else{
                    i = j + 1;
                    }
                    continue;

                }
                // reserved words and identifiers

                if (isLetter(CurrentChar))
                {
                    lex = CurrentChar.ToString();
                    j = i + 1;

                    while (j < n && (isLetter(SourceCode[j]) || isDigit(SourceCode[j])))
                    {
                        lex += SourceCode[j];
                        j++;
                    }

                    FindTokenClass(lex);
                    i = j - 1 ;
                }

                // digits    
                else if (isDigit(CurrentChar))
                {
                    lex = CurrentChar.ToString();
                    j = i + 1;

                    while (j < n && (isDigit(SourceCode[j])))
                    {
                        lex += SourceCode[j];
                        j++;
                    }
                    if (j + 1 < n && SourceCode[j] == '.' && isDigit(SourceCode[j + 1]))
                    {
                        lex += '.';
                        j++;
                        while (j < n && isDigit(SourceCode[j]))
                        {
                            lex += SourceCode[j];
                            j++;
                        }
                        if (j + 1 < n && SourceCode[j] == '.' && isDigit(SourceCode[j + 1]))
{
    Errors.Error_List.Add("Malformed number: more than one decimal point");
}
                    }

                    FindTokenClass(lex);
                    i = j - 1;
                }

                // Strings  "oiuytrdxcvbhjk"ilukyjhgf" "

                else if(CurrentChar =='"')
                {
                    lex = CurrentChar.ToString();
                    j = i + 1 ;

                    while (j < n && SourceCode[j] != '"' && SourceCode[j] != '\n')
                    {
                        lex += SourceCode[j];
                        j++;
                    }

                    if (j < n && SourceCode[j] == '"')
                    {
                        lex += '"';
                        FindTokenClass(lex);
                    }
                    else
                    {
                        Errors.Error_List.Add("unterminated string");
                    }

                    
                    i = j ;


                }

                // chars
                else if (CurrentChar == '\'')
                {
                    if ( j + 2 < n  && SourceCode[j+2] == '\'' &&
                    SourceCode[j+1] != '\n' && SourceCode[j+1] != '\r' 
                    && SourceCode[j+1] != '\'')
                    {
                        lex = SourceCode.Substring(i, 3);
                        FindTokenClass(lex);
                        i = j + 2 ;
                    }

                    else
                    {
                        Errors.Error_List.Add("Invaid char");
                    }
                }

                else
                {
                    string temp = CurrentChar.ToString() + next ;

                    if (temp == "==" ||temp ==  "!="||temp ==  "<="||temp == ">="||temp == "..")
                    {
                        FindTokenClass(temp);
                        i = i + 1 ;
                    }
                    else
                    {
                        FindTokenClass(CurrentChar.ToString());
                    }

                }
                
            }
            
            JASON_Compiler.TokenStream = Tokens;
        }
        void FindTokenClass(string Lex)
        {
            //Token_Class TC;
            Token Tok = new Token();
            Tok.lex = Lex;
            //Is it a reserved word?
            if (ReservedWords.ContainsKey(Lex))
            {
                Tok.token_type = ReservedWords[Lex];
            }

            //Is it an operator?
            else if (Operators.ContainsKey(Lex))
            {
                Tok.token_type = Operators[Lex];
            }

            //Is it a Delimiters?
            else if (Delimiters.ContainsKey(Lex))
            {
                Tok.token_type = Delimiters[Lex];
            }
            

            //Is it an identifier?

            else if (isIdentifier(Lex))
            {
                Tok.token_type = Token_Class.Identifier;
            }
            

            //Is it a Float?
            else if (isFloat(Lex))
            {
                Tok.token_type = Token_Class.FloatLiteral;
            }

             //Is it an int?
            else if (isInt(Lex))
            {
                Tok.token_type = Token_Class.IntLiteral;
            }

            // is it a string?
             else if (isString(Lex))
            {
                Tok.token_type = Token_Class.StringLiteral;
            }

            // is it a char?

             else if (isChar(Lex))
            {
                Tok.token_type = Token_Class.CharLiteral;
            }


            //Is it an undefined?

            else
            {
                Errors.Error_List.Add(Lex);
            }
            Tokens.Add(Tok);
        }

    

        bool isIdentifier(string lex)
        {
            bool isValid=true;
            // Check if the lex is an identifier or not.
            
            var re = new Regex(@"^[a-zA-Z_][a-zA-Z0-9_]*$", RegexOptions.Compiled);
            isValid = re.IsMatch(lex);

            return isValid;
        }
        bool isFloat(string lex)
        {
            bool isValid = true;
            // Check if the lex is a constant (Number) or not.

            var re = new Regex(@"^(-)?[0-9]+(\.[0-9]+)$", RegexOptions.Compiled);
            isValid = re.IsMatch(lex);

            return isValid;
        }

        bool isInt(string lex)
        {
            bool isValid = true;
            // Check if the lex is a constant (Number) or not.

            var re = new Regex(@"^(-)?[0-9]+$", RegexOptions.Compiled);
            isValid = re.IsMatch(lex);

            return isValid;
        }

        bool isLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
        }
 
        bool isDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        bool isString(string lex)  
        {
            bool isValid = true;

            var re = new Regex("^\"[^\"\\r\\n]*\"$", RegexOptions.Compiled);
            isValid = re.IsMatch(lex);

            return isValid;
        }

        bool isChar(string lex)
        {
            bool isValid = true;

            var re = new Regex(@"^'[^'\r\n]'$", RegexOptions.Compiled);
            isValid = re.IsMatch(lex);

            return isValid;
        }
    }
}
