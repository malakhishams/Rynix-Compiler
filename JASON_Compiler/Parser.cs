using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JASON_Compiler
{
    public class Node
    {
        public List<Node> Children = new List<Node>();

        public string Name;
        public string Lexeme;
        public Node(string N)
        {
            this.Name = N;
            
        }
    }
    public class Parser
    {
        int InputPointer = 0;
        int loopDepth = 0;
        List<Token> TokenStream;
        public Node root;

        public Node StartParsing(List<Token> TokenStream)
        {
            this.InputPointer = 0;
            this.loopDepth = 0;
            this.TokenStream = TokenStream;
            root = new Node("Program");
            root.Children.Add(Program());
            return root;
        }

        Token_Class? Peek()
        {
            if (InputPointer < TokenStream.Count)
            {
                return TokenStream[InputPointer].token_type;
            }
            return null;
        }

        bool IsNext(params Token_Class[] types)
        { //here we made the passing of types array and not a single value to reduce checking by oring.
            Token_Class? token = Peek();
            return token.HasValue && types.Contains(token.Value);
        }



        //repor an error at the current token and skip it
        void SyntaxError(string expected)
        {
            if (InputPointer < TokenStream.Count)
            {
                Errors.Error_List.Add("Parsing Error: Expected " + expected + " and "
                    + TokenStream[InputPointer].token_type.ToString() + "  found\r\n");
                InputPointer++;
            }
            else
            {
                Errors.Error_List.Add("Parsing Error: Expected " + expected + "\r\n");
            }
        }





        //first terminal from every rule,, why in array? cause we can have alot of orring in one rule.


        // FIRST(Expr) = { - } U FIRST(Primary)
        static readonly Token_Class[] FirstExpr = {
            Token_Class.MinusOp,
            Token_Class.IntLiteral, Token_Class.FloatLiteral,
            Token_Class.StringLiteral, Token_Class.CharLiteral,
            Token_Class.True, Token_Class.False, Token_Class.Null,
            Token_Class.Identifier,
            Token_Class.LParanthesis, Token_Class.LBracket,
            Token_Class.New, Token_Class.Input
        };

        // FIRST(Statement) = FIRST(Expr) U statement keywords U { var, val }
        static readonly Token_Class[] FirstStatement = FirstExpr.Concat(new[] {
            Token_Class.If, Token_Class.While, Token_Class.For,
            Token_Class.Return, Token_Class.Print,
            Token_Class.Break, Token_Class.Continue,
            Token_Class.Var, Token_Class.Val
        }).ToArray();

        // FIRST(Member) = { var, val, fun, init }
        static readonly Token_Class[] FirstMember = {
            Token_Class.Var, Token_Class.Val, Token_Class.Fun, Token_Class.Init
        };

        static readonly Token_Class[] RelOps = {
            Token_Class.EqualEqualOp, Token_Class.NotEqualOp,
            Token_Class.LessThanOp, Token_Class.GreaterThanOp,
            Token_Class.LessEqualOp, Token_Class.GreaterEqualOp
        };
        static readonly Token_Class[] AddOps = { Token_Class.PlusOp, Token_Class.MinusOp };
        static readonly Token_Class[] MulOps = { Token_Class.MultiplyOp, Token_Class.DivideOp, Token_Class.ModOp };
        static readonly Token_Class[] Types = {Token_Class.Int, Token_Class.Float, Token_Class.String,
                       Token_Class.Bool, Token_Class.Char,Token_Class.Identifier };

        //functions

        Node Program()
        {
            Node program = new Node("Program");
            program.Children.Add(TopItems());


            //program.Children.Add(match(Token_Class.Dot));
            MessageBox.Show("Success");
            return program;
        }

        Node TopItems()
        {
            Node topItems = new Node("TopItems");


            if (IsNext(Token_Class.Fun))
            {
                topItems.Children.Add(match(Token_Class.Fun));
                topItems.Children.Add(FunRest());

            }
            else if (IsNext(Token_Class.Class))
            {
                topItems.Children.Add(ClassDecl());
                topItems.Children.Add(TopItems());
            }
            else if (IsNext(FirstStatement))
            {
                topItems.Children.Add(Statement());
                topItems.Children.Add(TopItems());
            }
            else
            {
                // the program must contain a main function
                SyntaxError("Function or class or Statement");
            }

            return topItems;
        }


        Node FunRest()
        {
            Node funRest = new Node("FunRest");
            if (IsNext(Token_Class.Main))
            {
                funRest.Children.Add(match(Token_Class.Main));
                funRest.Children.Add(match(Token_Class.LParanthesis));
                funRest.Children.Add(match(Token_Class.RParanthesis));
                funRest.Children.Add(match(Token_Class.Colon));
                funRest.Children.Add(ReturnType());
                funRest.Children.Add(Block());

            }
            else if (IsNext(Token_Class.Identifier))
            {
                funRest.Children.Add(match(Token_Class.Identifier));
                funRest.Children.Add(match(Token_Class.LBracket));
                funRest.Children.Add(Params());
                funRest.Children.Add(match(Token_Class.RBracket));
                funRest.Children.Add(match(Token_Class.Colon));
                funRest.Children.Add(ReturnType());
                funRest.Children.Add(Block());
                funRest.Children.Add(TopItems());
            }
            return funRest;
        }

        //variables
        // 4. VarDecl -> DeclWord id VarRest
        Node VarDecl()
        {
            Node varDecl = new Node("VarDecl");
            varDecl.Children.Add(DeclWord());
            varDecl.Children.Add(match(Token_Class.Identifier));
            varDecl.Children.Add(VarRest());
            return varDecl;
        }
        // 5. VarRest -> : Type InitOption | = Expr
        Node VarRest()
        {
            Node varRest = new Node("VarRest");
            if (IsNext(Token_Class.EqualOp))
            {
                varRest.Children.Add(match(Token_Class.EqualOp));
                varRest.Children.Add(Expr());
            }
            else
            {
                varRest.Children.Add(match(Token_Class.Colon));   // reports error for bare "var x"
                varRest.Children.Add(Type());
                varRest.Children.Add(InitOption());
            }
            return varRest;
        }
        // 6. DeclWord -> var | val
        Node DeclWord()
        {
            Node declWord = new Node("DeclWord");
            if (IsNext(Token_Class.Val))
                declWord.Children.Add(match(Token_Class.Val));
            else
                declWord.Children.Add(match(Token_Class.Var));
            return declWord;
        }

        // 7. InitOption -> = Expr | e
        Node InitOption()
        {
            if (!IsNext(Token_Class.EqualOp))
                return null;
            Node initOption = new Node("InitOption");
            initOption.Children.Add(match(Token_Class.EqualOp));
            initOption.Children.Add(Expr());
            return initOption;
        }

        // 8. FunDecl -> fun id ( Params ) : ReturnType Block   (class methods)
        Node FunDecl()
        {
            Node funDecl = new Node("FunDecl");
            funDecl.Children.Add(match(Token_Class.Fun));
            funDecl.Children.Add(match(Token_Class.Identifier));
            funDecl.Children.Add(match(Token_Class.LParanthesis));
            funDecl.Children.Add(Params());
            funDecl.Children.Add(match(Token_Class.RParanthesis));
            funDecl.Children.Add(match(Token_Class.Colon));
            funDecl.Children.Add(ReturnType());
            funDecl.Children.Add(Block());
            return funDecl;
        }
        Node ReturnType()
        {
            Node returnType = new Node("ReturnType");
            if (IsNext(Token_Class.Void))
                returnType.Children.Add(match(Token_Class.Void));
            else
                returnType.Children.Add(Type());
            return returnType;
        }
        // 10. Params -> ParamList | e
        Node Params()
        {
            if (!IsNext(Token_Class.Identifier))
                return null;
            Node parameters = new Node("Params");
            parameters.Children.Add(ParamList());
            return parameters;
        }
        // 11. ParamList -> Param ParamTail
        Node ParamList()
        {
            Node paramList = new Node("ParamList");
            paramList.Children.Add(Param());
            paramList.Children.Add(ParamTail());
            return paramList;
        }
        // 12. ParamTail -> , ParamList | e
        Node ParamTail()
        {
            if (!IsNext(Token_Class.Comma))
                return null;
            Node paramTail = new Node("ParamTail");
            paramTail.Children.Add(match(Token_Class.Comma));
            paramTail.Children.Add(ParamList());
            return paramTail;
        }

        // 13. Param -> id : Type
        Node Param()
        {
            Node param = new Node("Param");
            param.Children.Add(match(Token_Class.Identifier));
            param.Children.Add(match(Token_Class.Colon));
            param.Children.Add(Type());
            return param;
        }
        //  (Classes)  

        // 14. ClassDecl -> class id { Members }
        Node ClassDecl()
        {
            Node classDecl = new Node("ClassDecl");
            classDecl.Children.Add(match(Token_Class.Class));
            classDecl.Children.Add(match(Token_Class.Identifier));
            classDecl.Children.Add(match(Token_Class.LBrace));
            classDecl.Children.Add(Members());
            classDecl.Children.Add(match(Token_Class.RBrace));
            return classDecl;
        }

        // 15. Members -> Member Members | e
        Node Members()
        {
            if (!IsNext(FirstMember))
                return null;
            Node members = new Node("Members");
            members.Children.Add(Member());
            members.Children.Add(Members());
            return members;
        }


        // 16. Member -> VarDecl | FunDecl | ConstructorDecl
        Node Member()
        {
            Node member = new Node("Member");
            if (IsNext(Token_Class.Fun))
                member.Children.Add(FunDecl());
            else if (IsNext(Token_Class.Init))
                member.Children.Add(ConstructorDecl());
            else
                member.Children.Add(VarDecl());
            return member;
        }

        // 17. ConstructorDecl -> init ( Params ) Block
        Node ConstructorDecl()
        {
            Node constructorDecl = new Node("ConstructorDecl");
            constructorDecl.Children.Add(match(Token_Class.Init));
            constructorDecl.Children.Add(match(Token_Class.LParanthesis));
            constructorDecl.Children.Add(Params());
            constructorDecl.Children.Add(match(Token_Class.RParanthesis));
            constructorDecl.Children.Add(Block());
            return constructorDecl;
        }
        //  (Types) 



        // 18. Type -> Int | Float | String | Bool | Char | Array < Type > | id
        Node Type()
        {
            Node type = new Node("Type");
            if (IsNext(Types))
            {
                type.Children.Add(match(Peek().Value));
            }
            else if (IsNext(Token_Class.Array))
            {
                type.Children.Add(match(Token_Class.Array));
                type.Children.Add(match(Token_Class.LessThanOp));
                type.Children.Add(Type());
                type.Children.Add(match(Token_Class.GreaterThanOp));
            }
            else
            {
                SyntaxError("Type");
            }
            return type;
        }
        //  (Block & Statements) 

        // 19. Block -> { Statements }
        Node Block()
        {
            Node block = new Node("Block");
            block.Children.Add(match(Token_Class.LBrace));
            block.Children.Add(Statements());
            block.Children.Add(match(Token_Class.RBrace));
            return block;
        }
        // 20. Statements -> Statement Statements | e
        Node Statements()
        {
            if (!IsNext(FirstStatement))
                return null;
            Node statements = new Node("Statements");
            statements.Children.Add(Statement());
            statements.Children.Add(Statements());
            return statements;
        }

        // 21. Statement -> IfStmt | WhileLoop | ForLoop | ReturnStmt | PrintStmt
        //                | break | continue | ExprStmt | VarDecl
        Node Statement()
        {
            Node statement = new Node("Statement");
            if (IsNext(Token_Class.If))
                statement.Children.Add(IfStmt());
            else if (IsNext(Token_Class.While))
                statement.Children.Add(WhileLoop());
            else if (IsNext(Token_Class.For))
                statement.Children.Add(ForLoop());
            else if (IsNext(Token_Class.Return))
                statement.Children.Add(ReturnStmt());
            else if (IsNext(Token_Class.Print))
                statement.Children.Add(PrintStmt());
            else if (IsNext(Token_Class.Break, Token_Class.Continue))
            {
                if (loopDepth == 0)
                    Errors.Error_List.Add("Parsing Error: " + Peek().Value.ToString()
                        + " must be inside a loop body\r\n");
                statement.Children.Add(match(Peek().Value));
            }
            else if (IsNext(Token_Class.Var, Token_Class.Val))
                statement.Children.Add(VarDecl());
            else
                statement.Children.Add(ExprStmt());
            return statement;
        }

        // 22. IfStmt -> if Expr Block ElseBlock
        Node IfStmt()
        {
            Node ifStmt = new Node("IfStmt");
            ifStmt.Children.Add(match(Token_Class.If));
            ifStmt.Children.Add(Expr());
            ifStmt.Children.Add(Block());
            ifStmt.Children.Add(ElseBlock());
            return ifStmt;
        }
        // 23. ElseBlock -> else Block | e
        Node ElseBlock()
        {
            if (!IsNext(Token_Class.Else))
                return null;
            Node elseBlock = new Node("ElseBlock");
            elseBlock.Children.Add(match(Token_Class.Else));
            elseBlock.Children.Add(Block());
            return elseBlock;
        }
        // 24. WhileLoop -> while Expr Block
        Node WhileLoop()
        {
            Node whileLoop = new Node("WhileLoop");
            whileLoop.Children.Add(match(Token_Class.While));
            whileLoop.Children.Add(Expr());
            loopDepth++;
            whileLoop.Children.Add(Block());
            loopDepth--;
            return whileLoop;
        }
        // 25. ReturnStmt -> return Expr
        Node ReturnStmt()
        {
            Node returnStmt = new Node("ReturnStmt");
            returnStmt.Children.Add(match(Token_Class.Return));
            returnStmt.Children.Add(Expr());
            return returnStmt;
        }

        // 26. PrintStmt -> print ( Args )
        Node PrintStmt()
        {
            Node printStmt = new Node("PrintStmt");
            printStmt.Children.Add(match(Token_Class.Print));
            printStmt.Children.Add(match(Token_Class.LParanthesis));
            printStmt.Children.Add(Args());
            printStmt.Children.Add(match(Token_Class.RParanthesis));
            return printStmt;
        }

        // 27. ForLoop -> for id in Arith RangeOption Block
        Node ForLoop()
        {
            Node forLoop = new Node("ForLoop");
            forLoop.Children.Add(match(Token_Class.For));
            forLoop.Children.Add(match(Token_Class.Identifier));
            forLoop.Children.Add(match(Token_Class.In));

            Node start = Arith();
            Node range = RangeOption();
            if (ContainsFloat(start) || ContainsFloat(range))
                Errors.Error_List.Add("Parsing Error: for loop range must use integer values, not float\r\n");
            forLoop.Children.Add(start);
            forLoop.Children.Add(range);

            loopDepth++;
            forLoop.Children.Add(Block());
            loopDepth--;
            return forLoop;
        }

        // 28. RangeOption -> .. Arith | e

        // true if a FloatLiteral appears anywhere inside this subtree
        bool ContainsFloat(Node node)
        {
            if (node == null) return false;
            if (node.Name == Token_Class.FloatLiteral.ToString()) return true;
            foreach (Node child in node.Children)
                if (ContainsFloat(child)) return true;
            return false;
        }

        Node RangeOption()
        {
            if (!IsNext(Token_Class.RangeOp))
                return null;
            Node rangeOption = new Node("RangeOption");
            rangeOption.Children.Add(match(Token_Class.RangeOp));
            rangeOption.Children.Add(Arith());
            return rangeOption;
        }
        //  (Assignments & Call Statements)

        // 29. ExprStmt -> Expr ExprStmt'
        Node ExprStmt()
        {
            Node exprStmt = new Node("ExprStmt");
            exprStmt.Children.Add(Expr());
            exprStmt.Children.Add(ExprStmtTail());
            return exprStmt;
        }
        // 30. ExprStmt' -> = Expr | e
        Node ExprStmtTail()
        {
            if (!IsNext(Token_Class.EqualOp))
                return null;
            Node exprStmtTail = new Node("ExprStmt'");
            exprStmtTail.Children.Add(match(Token_Class.EqualOp));
            exprStmtTail.Children.Add(Expr());
            return exprStmtTail;
        }
        //  (Expressions) 
        // 31. Expr -> Arith RelationTail
        Node Expr()
        {
            Node expr = new Node("Expr");
            expr.Children.Add(Arith());
            expr.Children.Add(RelationTail());
            return expr;
        }

        // 32. RelationTail -> RelOp Arith | e
        Node RelationTail()
        {
            if (!IsNext(RelOps))
                return null;
            Node relationTail = new Node("RelationTail");
            relationTail.Children.Add(RelOp());
            relationTail.Children.Add(Arith());
            return relationTail;
        }
        // 33. Arith -> Term ArithTail
        Node Arith()
        {
            Node arith = new Node("Arith");
            arith.Children.Add(Term());
            arith.Children.Add(ArithTail());
            return arith;
        }
        // 34. ArithTail -> AddOp Term ArithTail | e
        Node ArithTail()
        {
            if (!IsNext(AddOps))
                return null;
            Node arithTail = new Node("ArithTail");
            arithTail.Children.Add(AddOp());
            arithTail.Children.Add(Term());
            arithTail.Children.Add(ArithTail());
            return arithTail;
        }

        // 35. Term -> Unary TermTail
        Node Term()
        {
            Node term = new Node("Term");
            term.Children.Add(Unary());
            term.Children.Add(TermTail());
            return term;
        }
        // 36. TermTail -> MulOp Unary TermTail | e
        Node TermTail()
        {
            if (!IsNext(MulOps))
                return null;
            Node termTail = new Node("TermTail");
            termTail.Children.Add(MulOp());
            termTail.Children.Add(Unary());
            termTail.Children.Add(TermTail());
            return termTail;
        }

        // 37. Unary -> - Unary | PostFix
        Node Unary()
        {
            Node unary = new Node("Unary");
            if (IsNext(Token_Class.MinusOp))
            {
                unary.Children.Add(match(Token_Class.MinusOp));
                unary.Children.Add(Unary());
            }
            else
            {
                unary.Children.Add(PostFix());
            }
            return unary;
        }

        // 38. PostFix -> Primary PostFixTail
        Node PostFix()
        {
            Node postFix = new Node("PostFix");
            postFix.Children.Add(Primary());
            postFix.Children.Add(PostFixTail());
            return postFix;
        }

        // 39. PostFixTail -> [ Expr ] PostFixTail | . id PostFixTail
        //                  | ( Args ) PostFixTail | e
        Node PostFixTail()
        {
            Node postFixTail = new Node("PostFixTail");
            if (IsNext(Token_Class.LBracket))          // array index: a[i]
            {
                postFixTail.Children.Add(match(Token_Class.LBracket));
                postFixTail.Children.Add(Expr());
                postFixTail.Children.Add(match(Token_Class.RBracket));
            }
            else if (IsNext(Token_Class.Dot))          // member access: obj.name
            {
                postFixTail.Children.Add(match(Token_Class.Dot));
                postFixTail.Children.Add(match(Token_Class.Identifier));
            }
            else if (IsNext(Token_Class.LParanthesis)) // call: f(x)
            {
                postFixTail.Children.Add(match(Token_Class.LParanthesis));
                postFixTail.Children.Add(Args());
                postFixTail.Children.Add(match(Token_Class.RParanthesis));
            }
            else
            {
                return null;                           // e
            }
            postFixTail.Children.Add(PostFixTail());
            return postFixTail;
        }

        // 40. Primary -> intLiteral | floatLiteral | stringLiteral | charLiteral
        //              | true | false | null | id | ( Expr ) | [ Args ]
        //              | new id ( Args ) | input ( )
        Node Primary()
        {
            Node primary = new Node("Primary");
            if (IsNext(Token_Class.IntLiteral, Token_Class.FloatLiteral,
                       Token_Class.StringLiteral, Token_Class.CharLiteral,
                       Token_Class.True, Token_Class.False, Token_Class.Null,
                       Token_Class.Identifier))
            {
                primary.Children.Add(match(Peek().Value));
            }
            else if (IsNext(Token_Class.LParanthesis))   // ( Expr )
            {
                primary.Children.Add(match(Token_Class.LParanthesis));
                primary.Children.Add(Expr());
                primary.Children.Add(match(Token_Class.RParanthesis));
            }
            else if (IsNext(Token_Class.LBracket))       // [ Args ]  array literal
            {
                primary.Children.Add(match(Token_Class.LBracket));
                primary.Children.Add(Args());
                primary.Children.Add(match(Token_Class.RBracket));
            }
            else if (IsNext(Token_Class.New))            // new id ( Args )
            {
                primary.Children.Add(match(Token_Class.New));
                primary.Children.Add(match(Token_Class.Identifier));
                primary.Children.Add(match(Token_Class.LParanthesis));
                primary.Children.Add(Args());
                primary.Children.Add(match(Token_Class.RParanthesis));
            }
            else if (IsNext(Token_Class.Input))          // input ( )
            {
                primary.Children.Add(match(Token_Class.Input));
                primary.Children.Add(match(Token_Class.LParanthesis));
                primary.Children.Add(match(Token_Class.RParanthesis));
            }
            else
            {
                SyntaxError("Expression");
            }
            return primary;
        }


        //  (Arguments)  


        // 41. Args -> ExprList | e
        Node Args()
        {
            if (!IsNext(FirstExpr))
                return null;
            Node args = new Node("Args");
            args.Children.Add(ExprList());
            return args;
        }

        // 42. ExprList -> Expr ExprList'
        Node ExprList()
        {
            Node exprList = new Node("ExprList");
            exprList.Children.Add(Expr());
            exprList.Children.Add(ExprListTail());
            return exprList;
        }

        // 43. ExprList' -> , ExprList | e
        Node ExprListTail()
        {
            if (!IsNext(Token_Class.Comma))
                return null;
            Node exprListTail = new Node("ExprList'");
            exprListTail.Children.Add(match(Token_Class.Comma));
            exprListTail.Children.Add(ExprList());
            return exprListTail;
        }


        //  (Operations)  


        // 44. RelOp -> == | != | < | > | <= | >=
        Node RelOp()
        {
            Node relOp = new Node("RelOp");
            relOp.Children.Add(match(Peek().Value));   // caller already checked IsNext(RelOps)
            return relOp;
        }

        // 45. AddOp -> + | -
        Node AddOp()
        {
            Node addOp = new Node("AddOp");
            addOp.Children.Add(match(Peek().Value));   // caller already checked IsNext(AddOps)
            return addOp;
        }

        // 46. MulOp -> * | / | %
        Node MulOp()
        {
            Node mulOp = new Node("MulOp");
            mulOp.Children.Add(match(Peek().Value));   // caller already checked IsNext(MulOps)
            return mulOp;
        }










        // Implement your logic here

        public Node match(Token_Class ExpectedToken)
        {

            if (InputPointer < TokenStream.Count)
            {
                if (ExpectedToken == TokenStream[InputPointer].token_type)
                {
                    InputPointer++;
                    Node newNode = new Node(ExpectedToken.ToString());
                    newNode.Lexeme = TokenStream[InputPointer].lex;

                    return newNode;

                }

                else
                {
                    Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedToken.ToString() + " and " +
                        TokenStream[InputPointer].token_type.ToString() +
                        "  found\r\n");
                    InputPointer++;
                    return null;
                }
            }
            else
            {
                Errors.Error_List.Add("Parsing Error: Expected "
                        + ExpectedToken.ToString() + "\r\n");
                InputPointer++;
                return null;
            }
        }

        public static TreeNode PrintParseTree(Node root)
        {
            TreeNode tree = new TreeNode("Parse Tree");
            TreeNode treeRoot = PrintTree(root);
            if (treeRoot != null)
                tree.Nodes.Add(treeRoot);
            return tree;
        }
        static TreeNode PrintTree(Node root)
        {
            if (root == null || root.Name == null)
                return null;
            TreeNode tree = new TreeNode(root.Name);
            if (root.Children.Count == 0)
                return tree;
            foreach (Node child in root.Children)
            {
                if (child == null)
                    continue;
                tree.Nodes.Add(PrintTree(child));
            }
            return tree;
        }
    }
}