#nullable disable
using Microsoft.VisualStudio.TestTools.UnitTesting;

using OpNode2Lib;
using System;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Threading;

namespace OpNodeTest2
{
    [TestClass]
    public class UnitTest_BasicNode_ops
    {
        [TestMethod]
        public void TestValidXmlName_Static_Only()
        {
            // Test valid names
            Assert.IsTrue(Node.IsValidXmlName("validName"));
            Assert.IsTrue(Node.IsValidXmlName("valid_name"));
            Assert.IsTrue(Node.IsValidXmlName("valid-name"));
            Assert.IsTrue(Node.IsValidXmlName("valid.name"));
            Assert.IsTrue(Node.IsValidXmlName("validName123"));
            Assert.IsTrue(Node.IsValidXmlName("validName_123"));
            Assert.IsTrue(Node.IsValidXmlName("validName-123"));
            Assert.IsTrue(Node.IsValidXmlName("validName.123"));
        }

        [TestMethod]
        public void TestInvalidXmlName_Static_Only()
        {
            // Test invalid names - all static method calls
            Assert.IsFalse(Node.IsValidXmlName("1invalidName")); // starts with digit
            Assert.IsFalse(Node.IsValidXmlName("@invalidName")); // invalid character
            Assert.IsFalse(Node.IsValidXmlName("invalid name")); // contains space
            Assert.IsFalse(Node.IsValidXmlName("invalid<name>")); // contains <
            Assert.IsFalse(Node.IsValidXmlName("invalid>name")); // contains >
            Assert.IsFalse(Node.IsValidXmlName("invalid&name")); // contains &
            Assert.IsFalse(Node.IsValidXmlName("invalid'name")); // contains '
            Assert.IsFalse(Node.IsValidXmlName("invalid\"name")); // contains "
            Assert.IsFalse(Node.IsValidXmlName("")); // empty string
            Assert.IsFalse(Node.IsValidXmlName(null)); // null string
        }

        [TestMethod]
        public void TestEdgeCases_StaticMethods()
        {
            // Test edge cases for static validation
            Assert.IsFalse(Node.IsValidXmlName(""));
            Assert.IsFalse(Node.IsValidXmlName("   "));
            Assert.IsFalse(Node.IsValidXmlName("123"));
            Assert.IsFalse(Node.IsValidXmlName("9abc"));
            
            // Test single character names
            Assert.IsTrue(Node.IsValidXmlName("a"));
            Assert.IsTrue(Node.IsValidXmlName("Z"));
            Assert.IsFalse(Node.IsValidXmlName("1"));
            Assert.IsFalse(Node.IsValidXmlName("@"));
        }

        // These tests require Node instantiation - may have STA threading issues
        [TestMethod]
        public void Create_Root_OpNode_Simple()
        {
            var pRoot = new Node("TestName", "TestValue");
            Assert.IsNotNull(pRoot);
            Assert.AreEqual("TestName", pRoot.getName());
            Assert.AreEqual("TestValue", pRoot.getValue());
        }

        [TestMethod]
        public void TestSetName_Direct()
        {
            var NodeInstance = new Node();
            NodeInstance.setName("validName");
            Assert.AreEqual("validName", NodeInstance.getName());
        }

        // Debug test to understand what's happening
        [TestMethod]
        public void Debug_SetName_Issue()
        {
            var NodeInstance = new Node();
            
            // Check initial state
            string initialName = NodeInstance.getName();
            Console.WriteLine($"Initial name: '{initialName}'");
            
            // Check if name is valid
            bool isValid = Node.IsValidXmlName("validName");
            Console.WriteLine($"IsValidXmlName('validName'): {isValid}");
            
            // Set the name
            NodeInstance.setName("validName");
            
            // Check final state
            string finalName = NodeInstance.getName();
            Console.WriteLine($"Final name: '{finalName}'");
            
            Assert.AreEqual("validName", finalName);
        }
    }
}


