using System;
using System.Collections.Generic;
using System.Linq;

namespace JASON_Compiler
{
    public class Symbol // You can change this part for Rynix
    {
        public string Name;
        public string Type;
        public string Kind;
        public string Scope;

        public Symbol(string name, string type, string kind, string scope) // You can change this part for Rynix
        {
            Name = name;
            Type = type;
            Kind = kind;
            Scope = scope;
        }
    }
    public class SymbolTable // You can change this part for Rynix (e.g. check scope)
    {
        public List<Symbol> Symbols = new List<Symbol>();
        public bool Exists(string name, string CurrentScope)
        {   // check whether the table has the given name (variable or procedure)
            return Symbols.Any(s => s.Name == name && s.Scope == CurrentScope);
        }
        public void Add(Symbol symbol)
        {   // add new symbol (variable or procedure)
            Symbols.Add(symbol);
        }
        public Symbol Lookup(string name, string CurrentScope)
        {   // return the first element with this value or default element
            return Symbols.FirstOrDefault(s => s.Name == name && s.Scope == CurrentScope);
        }
    }
    public class SemanticAnalyzer
    {
        public SymbolTable symbolTable = new SymbolTable();
        public string CurrentScope = "Global"; // keep up with your scope (global, specific function, class name, etc...)
        int blockCounter = 0;
        int loopDepth = 0; // check break , continue statements
        string currentRetType = null; // null = outside any function
        Dictionary<Node, string> exprTypes = new Dictionary<Node, string>();
        bool IsNum(string t) => t == "Int" || t == "Float";

        public void StartSemanticAnalysis(Node root)
        {
            symbolTable = new SymbolTable();
            CurrentScope = "Global";
            blockCounter = 0;
            loopDepth = 0;
            currentRetType = null;
            exprTypes.Clear();
            Analyze(root);
        }
        // Add any required functions for tree traverse
        void Report(int rule, string msg)
        {
            Errors.Error_List.Add("Semantic Error (rule " + rule + "): " + msg + "\r\n");
        }
        string TypeToString(Node t)
        {
            if (t == null || t.Children.Count == 0 || t.Children[0] == null) return "unknown";
            Node first = t.Children[0];
            if (first.Name == Token_Class.Array.ToString() && t.Children.Count > 2)
                return "Array<" + TypeToString(t.Children[2]) + ">";
            return first.Lexeme ?? "unknown";
        }
        Symbol LookINScopes(string name)
        {
            string scope = CurrentScope;
            while (true)
            {
                Symbol s = symbolTable.Lookup(name, scope);
                if (s != null) return s;
                int lastDot = scope.LastIndexOf('.');
                if (lastDot < 0) return null;
                scope = scope.Substring(0, lastDot);
            }
        }
        bool KnownType(string type)
        {
            if (type == "unknown" || type == "Int" || type == "Float" || type == "String" ||
                type == "Bool" || type == "Char" || type == "Void") return true;
            if (type.StartsWith("Array<")) return KnownType(type.Substring(6, type.Length - 7));
            Symbol c = LookINScopes(type);
            return c != null && c.Kind == "class";
        }
        bool Compatible(string RHS, string LHS) // RHS = target type , LHS = source type
        {
            if (RHS == "unknown" || LHS == "unknown") return true;
            if (LHS == "null") return true;
            if (RHS == LHS) return true;
            if (RHS == "Float" && LHS == "Int") return true;
            return false;
        }
        void EnterScope(string name)
        {
            CurrentScope = CurrentScope + "." + name;
        }
        void ExitScope()
        {
            CurrentScope = CurrentScope.Substring(0, CurrentScope.LastIndexOf('.'));
        }
        string ExprType(Node expr)
        {
            if (expr == null)
                return "unknown";

            if (exprTypes.ContainsKey(expr))
                return exprTypes[expr];

            string result = "unknown";

            switch (expr.Name)
            {
                case "Primary":
                    {
                        if (expr.Children.Count == 0 || expr.Children[0] == null)
                            break;

                        Node varType = expr.Children[0];
                        switch (varType.Name)
                        {
                            case "IntLiteral":
                                result = "Int";
                                break;
                            case "FloatLiteral":
                                result = "Float";
                                break;
                            case "StringLiteral":
                                result = "String";
                                break;
                            case "CharLiteral":
                                result = "Char";
                                break;
                            case "Null":
                                result = "null";
                                break;
                            case "Input":
                                result = "String";
                                break;
                            case "True":
                            case "False":
                                result = "Bool";
                                break;
                            case "Identifier":
                                {
                                    Symbol s = LookINScopes(varType.Lexeme);
                                    if (s != null)
                                        result = s.Type;
                                    else
                                        Report(2, "'" + varType.Lexeme + "' is not declared");
                                    break;
                                }
                            case "New":
                                {
                                    if (expr.Children.Count > 1 && expr.Children[1] != null)
                                    {
                                        string className = expr.Children[1].Lexeme;
                                        Symbol c = LookINScopes(className);
                                        if (c != null && c.Kind == "class")
                                            result = className;
                                        else
                                            Report(2, "class '" + className + "' is not declared");
                                    }
                                    break;
                                }
                            case "LParanthesis":
                                if (expr.Children.Count > 1 && expr.Children[1] != null)
                                    result = ExprType(expr.Children[1]);
                                break;
                            case "LBracket": // var arr = [1,2,3]
                                {
                                    if (expr.Children.Count > 1 && expr.Children[1] != null)
                                    {
                                        Node args = expr.Children[1];
                                        if (args.Children.Count > 0 && args.Children[0] != null && args.Children[0].Children.Count > 0)
                                        {
                                            string arr_element = ExprType(args.Children[0].Children[0]);
                                            if (arr_element != "unknown")
                                                result = "Array<" + arr_element + ">";
                                        }
                                    }
                                    break;
                                }
                        }
                        break;
                    }
                case "PostFix":
                    {
                        result = ExprType(expr.Children[0]);
                        Node tail = null;
                        if (expr.Children.Count > 1)
                            tail = expr.Children[1];

                        while (tail != null && tail.Children.Count > 0 && tail.Children[0] != null)
                        {
                            string op = tail.Children[0].Name;
                            if (op == "LBracket")
                            {
                                string i = ExprType(tail.Children[1]);
                                if (i != "unknown" && i != "Int")
                                    Report(4, "array index must be Int");

                                if (result.StartsWith("Array<"))
                                    result = result.Substring(6, result.Length - 7);
                                else if (result != "unknown")
                                {
                                    Report(4, "'" + result + "' is not an array");
                                    result = "unknown";
                                }
                            }
                            else if (op == "Dot") // member access
                            {
                                string member = tail.Children[1].Lexeme;
                                if (result.StartsWith("Array<") && member == "length") // arr.length
                                    result = "Int";
                                else if (result != "unknown") // obj.member
                                {
                                    Symbol m = symbolTable.Lookup(member, "Global." + result);
                                    if (m == null) { Report(2, "'" + member + "' is not in " + result); result = "unknown"; }
                                    else result = m.Type;
                                }
                            }
                            if (tail.Children.Count > 2) // arr[i].member or obj.member[i]
                                tail = tail.Children[tail.Children.Count - 1];
                            else
                                tail = null;
                        }
                        break;
                    }
                case "Unary":
                    {
                        if (expr.Children[0].Name == "MinusOp")
                        {
                            string num = ExprType(expr.Children[1]);
                            if (num != "unknown" && !IsNum(num))
                            {
                                Report(4, "unary '-' requires a numeric operand");
                                result = "unknown";
                            }
                            else result = num;
                        }
                        else
                            result = ExprType(expr.Children[0]);
                        break;
                    }
                case "Term":
                case "Arith":
                    {
                        result = ExprType(expr.Children[0]);
                        Node tail = null;
                        if (expr.Children.Count > 1)
                            tail = expr.Children[1];

                        while (tail != null && tail.Children.Count > 1)
                        {
                            string right = ExprType(tail.Children[1]);

                            if (result == "unknown" || right == "unknown")
                                result = "unknown";
                            else if (IsNum(result) && IsNum(right))
                            {
                                if (result == "Float" || right == "Float")
                                    result = "Float";
                                else
                                    result = "Int";
                            }
                            else
                            {
                                Report(4, "cannot apply arithmetic operator to " + result + " and " + right);
                                result = "unknown";
                            }

                            if (tail.Children.Count > 2)
                                tail = tail.Children[2];
                            else
                                tail = null;
                        }
                        break;
                    }
                case "Expr":
                    {
                        result = ExprType(expr.Children[0]);
                        Node tail = null;
                        if (expr.Children.Count > 1)
                            tail = expr.Children[1];

                        while (tail != null && tail.Children.Count > 1)
                        {
                            string right = ExprType(tail.Children[1]);
                            if (result != "unknown" && right != "unknown")
                            {
                                bool bothNum = IsNum(result) && IsNum(right);
                                bool sameOrNull = (result == right) || result == "null" || right == "null";
                                if (!bothNum && !sameOrNull)
                                    Report(4, "cannot compare " + result + " with " + right);
                            }
                            result = "Bool";

                            if (tail.Children.Count > 2)
                                tail = tail.Children[2];
                            else
                                tail = null;
                        }
                        break;
                    }
                default:
                    if (expr.Children.Count == 1 && expr.Children[0] != null)
                        result = ExprType(expr.Children[0]);
                    break;
            }
            exprTypes[expr] = result;
            return result;
        }
        void CheckVarDecl(Node node)
        {
            if (node.Children.Count < 3) return;

            Node DeclWord = node.Children[0];
            Node id = node.Children[1];
            Node VarRest = node.Children[2];

            if (DeclWord == null || id == null) return;

            string kind = "variable";
            
            if (DeclWord.Children.Count > 0 && DeclWord.Children[0] != null)
                if (DeclWord.Children[0].Name == Token_Class.Val.ToString())
                    kind = "constant";

            string type = "unknown";
            Node Expr = null;
            Node init = null;

            if (VarRest != null && VarRest.Children.Count > 1 && VarRest.Children[0] != null)
            {
                if (VarRest.Children[0].Name == Token_Class.Colon.ToString())
                {
                    type = TypeToString(VarRest.Children[1]);
                    if (!KnownType(type))
                        Report(2, "type '" + type + "' is not declared");

                    if (VarRest.Children.Count > 2)
                        init = VarRest.Children[2];

                    if (init != null && init.Children.Count > 1)
                        Expr = init.Children[1];
                }
                else
                    Expr = VarRest.Children[1];
            }
            if (Expr != null)
            {
                string ExpT = ExprType(Expr);
                if (type == "unknown")
                {
                    if (ExpT != "null")
                        type = ExpT;
                }
                else if (!Compatible(type, ExpT))
                    Report(3, "cannot assign " + ExpT + " to variable of type " + type);
            }

            string name = id.Lexeme;
            if (symbolTable.Exists(name, CurrentScope))
                Report(1, "'" + name + "' is already declared in scope " + CurrentScope);
            else
                symbolTable.Add(new Symbol(name, type, kind, CurrentScope));
        }
        void DeclareFunction(string name, string kind, string retType, Node paramsNode, Node block)
        {
            List<string> pNames = new List<string>();
            List<string> pTypes = new List<string>();

            Node paramList = null;
            if (paramsNode != null && paramsNode.Children.Count > 0)
                paramList = paramsNode.Children[0];

            while (paramList != null)
            {
                Node param = paramList.Children[0];
                if (param != null && param.Children.Count >= 3 &&
                    param.Children[0] != null && param.Children[2] != null)
                {
                    pNames.Add(param.Children[0].Lexeme);
                    pTypes.Add(TypeToString(param.Children[2]));
                }

                Node tail = null;
                if (paramList.Children.Count > 1 && paramList.Children[1] != null)
                    tail = paramList.Children[1];

                if (tail != null && tail.Children.Count > 1)
                    paramList = tail.Children[1];
                else
                    paramList = null;
            }
            if (symbolTable.Exists(name, CurrentScope))
                Report(1, "'" + name + "' is already declared in scope " + CurrentScope);
            else
                symbolTable.Add(new Symbol(name, retType, kind, CurrentScope));

            EnterScope(name);

            for (int i = 0; i < pNames.Count; i++)
            {
                if (symbolTable.Exists(pNames[i], CurrentScope))
                    Report(1, "parameter '" + pNames[i] + "' is already declared in " + CurrentScope);
                else
                    symbolTable.Add(new Symbol(pNames[i], pTypes[i], "parameter", CurrentScope));
            }
            string savedRet = currentRetType;

            if (kind == "constructor")
                currentRetType = "Void";
            else
                currentRetType = retType;

            Analyze(block);
            currentRetType = savedRet;

            if (kind == "function" && retType != "Void" && !HasReturn(block))
                Report(7, "function '" + name + "' must return a value of type " + retType);

            ExitScope();
        }
        void CheckFunDecl(Node node)
        {
            if (node.Children.Count < 8) return;
            Node idNode = node.Children[1];
            if (idNode == null) return;

            string retType = "Void";
            Node rt = node.Children[6];
            if (rt != null && rt.Children.Count > 0 && rt.Children[0] != null)
            {
                Node r = rt.Children[0];
                if (r.Name == "Type") r = r.Children[0];
                retType = r.Lexeme ?? "unknown";
            }
            DeclareFunction(idNode.Lexeme, "function", retType, node.Children[3], node.Children[7]);
        }
        void CheckFunRest(Node node)
        {
            Node first = node.Children[0];
            if (first == null) return;

            string name;
            Node paramsNode = null;
            Node rt;
            Node block;
            Node rest = null;

            if (first.Name == Token_Class.Main.ToString())
            {
                name = "main";
                rt = node.Children[4];
                block = node.Children[5];
            }
            else
            {
                if (node.Children.Count < 8) return;
                name = first.Lexeme;
                paramsNode = node.Children[2];
                rt = node.Children[5];
                block = node.Children[6];
                rest = node.Children[7];
            }
            string retType = "Void";
            if (rt != null && rt.Children.Count > 0 && rt.Children[0] != null)
            {
                Node r = rt.Children[0];
                if (r.Name == "Type") r = r.Children[0];
                retType = r.Lexeme ?? "unknown";
            }
            DeclareFunction(name, "function", retType, paramsNode, block);
            Analyze(rest);
        }
        void CheckConstructorDecl(Node node)
        {
            string className = CurrentScope.Substring(CurrentScope.LastIndexOf('.') + 1);
            if (node.Children.Count < 5) return;
            DeclareFunction("init", "constructor", className, node.Children[2], node.Children[4]);
        }
        bool HasReturn(Node n)
        {
            if (n == null) return false;
            if (n.Name == "ReturnStmt") return true;
            foreach (Node c in n.Children)
                if (HasReturn(c)) return true;
            return false;
        }
        void CheckReturn(Node node)
        {
            if (node.Children.Count < 2) return;

            if (currentRetType == null)
            {
                Report(7, "return used outside of a function");
                return;
            }
            string t = ExprType(node.Children[1]);
            if (currentRetType == "Void")
                Report(7, "a Void function cannot return a value");
            else if (!Compatible(currentRetType, t))
                Report(7, "cannot return " + t + " from a function of type " + currentRetType);
        }
        void CheckClassDecl(Node node)
        {
            if (node.Children.Count < 4) return;
            Node id = node.Children[1];
            if (id == null) return;
            string name = id.Lexeme;

            if (symbolTable.Exists(name, CurrentScope))
                Report(1, "class '" + name + "' is already declared");
            else
                symbolTable.Add(new Symbol(name, name, "class", CurrentScope));

            EnterScope(name);
            Analyze(node.Children[3]);
            ExitScope();
        }
        void AnalyzeBlock(Node block)
        {
            if (block == null) return;
            blockCounter++;
            EnterScope("block" + blockCounter);
            Analyze(block);
            ExitScope();
        }
        void CheckIf(Node node)
        {
            if (node.Children.Count < 4) return;
            Analyze(node.Children[1]);
            string t = ExprType(node.Children[1]);
            if (t != "unknown" && t != "Bool")
                Report(6, "condition of if must be Bool, found " + t);

            AnalyzeBlock(node.Children[2]);

            Node els = node.Children[3];
            if (els != null && els.Children.Count > 1)
                AnalyzeBlock(els.Children[1]);
        }
        void CheckWhile(Node node)
        {
            if (node.Children.Count < 3) return;
            Analyze(node.Children[1]);
            string t = ExprType(node.Children[1]);
            if (t != "unknown" && t != "Bool")
                Report(6, "condition of while must be Bool, found " + t);

            loopDepth++;
            AnalyzeBlock(node.Children[2]);
            loopDepth--;
        }
        void CheckFor(Node node)
        {
            if (node.Children.Count < 6) return;
            Node var = node.Children[1];
            Node start = node.Children[3];
            Node range = node.Children[4];
            Analyze(start);
            Analyze(range);

            string varType = "unknown";
            string typstr = ExprType(start);
            if (range != null && range.Children.Count > 1)
            {
                string typend = ExprType(range.Children[1]);

                if (typstr != "unknown" && typstr != "Int")
                    Report(4, "for range must use Int, found " + typstr);
                if (typend != "unknown" && typend != "Int")
                    Report(4, "for range must use Int, found " + typend);
                varType = "Int";
            }
            else
            {
                if (typstr.StartsWith("Array<"))
                    varType = typstr.Substring(6, typstr.Length - 7);
                else if (typstr != "unknown")
                    Report(4, "'for ... in' needs an Array or a range, found " + typstr);
            }
            blockCounter++;
            EnterScope("block" + blockCounter);

            if (var != null)
                symbolTable.Add(new Symbol(var.Lexeme, varType, "variable", CurrentScope));

            loopDepth++;    
            Analyze(node.Children[5]);
            loopDepth--;
            ExitScope();
        }
        Node SimpleIdentifier(Node n)
        {
            while (n != null && (n.Name == "Expr" || n.Name == "Arith" ||
                                 n.Name == "Term" || n.Name == "PostFix"))
            {
                if (n.Children.Count > 1 && n.Children[1] != null) return null;
                n = n.Children[0];
            }
            if (n != null && n.Name == "Unary")
            {
                if (n.Children.Count == 0 || n.Children[0] == null || n.Children[0].Name != "PostFix")
                    return null;
                return SimpleIdentifier(n.Children[0]);
            }
            if (n != null && n.Name == "Primary" && n.Children.Count > 0 &&
                n.Children[0] != null && n.Children[0].Name == Token_Class.Identifier.ToString())
                return n.Children[0];
            return null;
        }
        void CheckAssignment(Node node)
        {
            if (node.Children.Count < 2) return;

            Node RHS = node.Children[1];
            if (RHS == null || RHS.Children.Count < 2) return;

            Node LHS = node.Children[0];
            string leftType = ExprType(LHS);
            string rightType = ExprType(RHS.Children[1]);

            Node id = SimpleIdentifier(LHS);
            if (id != null)
            {
                Symbol s = LookINScopes(id.Lexeme);
                if (s != null && (s.Kind == "constant" || s.Kind == "function" || s.Kind == "class"))
                {
                    Report(3, "cannot assign to " + s.Kind + " '" + id.Lexeme + "'");
                    return;
                }
            }
            if (!Compatible(leftType, rightType))
                Report(3, "cannot assign " + rightType + " to " + leftType);
        }
        List<Node> CollArgu(Node arg)
        {
            List<Node> list = new List<Node>();
            if (arg != null && arg.Children.Count > 0)
            {
                Node exprlist = arg.Children[0];
                while (exprlist != null)
                {
                    if (exprlist.Children.Count > 0 && exprlist.Children[0] != null)
                        list.Add(exprlist.Children[0]);

                    Node exprlist2 = exprlist.Children.Count > 1 ? exprlist.Children[1] : null;
                    if (exprlist2 != null && exprlist2.Children.Count > 1)
                        exprlist = exprlist2.Children[1];
                    else
                        exprlist = null;
                }
            }
            return list;
        }
        List<Symbol> ParamsOf(string funcScope)
        {
            return symbolTable.Symbols.Where(p => p.Scope == funcScope && p.Kind == "parameter").ToList();
        }
        void CheckArg(string name, List<Symbol> ps, List<Node> args)
        {
            if (ps.Count != args.Count)
            {
                Report(8, "'" + name + "' expects " + ps.Count + " argument(s) but got " + args.Count);
                return;
            }
            for (int i = 0; i < args.Count; i++)
            {
                string artype = ExprType(args[i]);
                if (!Compatible(ps[i].Type, artype))
                    Report(8, "argument " + (i + 1) + " of '" + name + "' must be " + ps[i].Type + ", found " + artype);
            }
        }
        void CheckCalls(Node postfix)
        {
            if (postfix == null || postfix.Children.Count < 2) return;

            Node prim = postfix.Children[0];
            Node tail = postfix.Children[1];

            if (prim == null || tail == null || tail.Children.Count == 0 || tail.Children[0] == null) return;

            if (tail.Children[0].Name == Token_Class.LParanthesis.ToString())
            {
                Node funName = prim.Children.Count > 0 ? prim.Children[0] : null;
                if (funName == null || funName.Name != Token_Class.Identifier.ToString())
                    return;

                Symbol f = LookINScopes(funName.Lexeme);
                if (f == null) return;
                if (f.Kind != "function")
                {
                    Report(8, "'" + funName.Lexeme + "' is not a function");
                    return;
                }
                CheckArg(f.Name, ParamsOf(f.Scope + "." + f.Name), CollArgu(tail.Children[1]));
            }
            else if (tail.Children[0].Name == Token_Class.Dot.ToString())
            {
                Node arg = tail.Children[tail.Children.Count - 1];

                if (arg == null || arg.Children.Count < 2 || arg.Children[0] == null ||
                    arg.Children[0].Name != Token_Class.LParanthesis.ToString())
                    return;

                Node funName = tail.Children[1];
                string objType = ExprType(prim);

                if (funName == null || objType == "unknown") return;

                Symbol s = symbolTable.Lookup(funName.Lexeme, "Global." + objType);

                if (s == null) return;
                if (s.Kind != "function")
                {
                    Report(8, "'" + funName.Lexeme + "' is not a function");
                    return;
                }
                CheckArg(s.Name, ParamsOf(s.Scope + "." + s.Name), CollArgu(arg.Children[1]));
            }
        }
        void CheckNew(Node prim)
        {
            if (prim.Children.Count < 4 || prim.Children[0] == null || prim.Children[1] == null ||
                prim.Children[0].Name != Token_Class.New.ToString()) return;

            string cname = prim.Children[1].Lexeme;
            Symbol c = LookINScopes(cname);
            if (c == null || c.Kind != "class") return;

            List<Node> args = CollArgu(prim.Children[3]);
            Symbol constructor = symbolTable.Lookup("init", c.Scope + "." + c.Name);

            if (constructor == null)
            {
                if (args.Count > 0)
                    Report(8, "class '" + cname + "' has no constructor that takes arguments");
            }
            else
                CheckArg(cname + ".init", ParamsOf(constructor.Scope + "." + constructor.Name), args);
        }
        void CheckPrint(Node node)
        {
            if (node.Children.Count < 3) return;

            foreach (Node arg in CollArgu(node.Children[2]))
            {
                Node id = SimpleIdentifier(arg);
                if (id != null)
                {
                    Symbol s = LookINScopes(id.Lexeme);
                    if (s != null && (s.Kind == "function" || s.Kind == "class"))
                    {
                        Report(5, "cannot print " + s.Kind + " '" + id.Lexeme + "'");
                        continue;
                    }
                }
                if (ExprType(arg) == "Void")
                    Report(5, "cannot print a Void value");
            }
        }
        void Analyze(Node node)
        {
            if (node == null) return;

            if (node.Name == "VarDecl") CheckVarDecl(node);
            if (node.Name == "FunRest") { CheckFunRest(node); return; }
            if (node.Name == "FunDecl") { CheckFunDecl(node); return; }
            if (node.Name == "ConstructorDecl") { CheckConstructorDecl(node); return; }
            if (node.Name == "ClassDecl") { CheckClassDecl(node); return; }
            if (node.Name == "IfStmt") { CheckIf(node); return; }
            if (node.Name == "WhileLoop") { CheckWhile(node); return; }
            if (node.Name == "ForLoop") { CheckFor(node); return; }

            if (node.Name == "Expr") ExprType(node);
            if (node.Name == "ExprStmt") CheckAssignment(node);
            if (node.Name == "ReturnStmt") CheckReturn(node);
            if (node.Name == "PostFix") CheckCalls(node);
            if (node.Name == "Primary") CheckNew(node);
            if (node.Name == "PrintStmt") CheckPrint(node);
            if (node.Name == "Break" || node.Name == "Continue")
            {
                if (loopDepth == 0)
                    Report(9, node.Name + " must be inside a loop");
                return;
            }

            foreach (Node child in node.Children)
                Analyze(child);
        }
    }
}